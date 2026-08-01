using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class PseudoCodeChecker : MonoBehaviour
{
    public static PseudoCodeChecker Instance { get; private set; }

    [SerializeField] private Transform   areaSusun;
    [SerializeField] private TMP_Text    outputText;
    [SerializeField] private Button      ifButton;
    [SerializeField] private Button      aksiButton;
    [SerializeField] private Button      runButton;
    [SerializeField] private Button      clearButton;
    [SerializeField] private GameObject  ifBlockPrefab;
    [SerializeField] private GameObject  aksiBlockPrefab;

    private int currentStep    = 0;
    private int wrongAttempts  = 0;
    private readonly List<(string type, string text)> expectedRows = new List<(string, string)>();

    // Urutan bahan sesuai resep (mis. ["kol","tomat","roti"]) — dipakai validasi ambil bahan & susun piring
    private readonly List<string> bahanOrder = new List<string>();
    // Index bahanOrder yang berkaitan dengan tiap pasangan IF-AKSI di expectedRows (-1 = bukan tahap bahan, mis. piring/antar)
    private readonly List<int> stepBahanIndex = new List<int>();

    private PlateKitchenObject currentPlate = null;
    private int plateAddIdx = 0;
    private bool plateOrderOk = true;

    private static readonly Dictionary<string, string> ingredientDisplayName = new Dictionary<string, string>()
    {
        { "cabbageslices",   "kol"   },
        { "tomatoslices",    "tomat" },
        { "meatpattycooked", "daging"},
        { "bread",           "roti"  },
        { "cheeseslices",    "keju"  },
    };

    private static readonly Dictionary<string, List<string>> ingredientActions = new Dictionary<string, List<string>>()
    {
        { "cabbageslices",   new List<string> { "ambil", "potong",   "simpan" } },
        { "tomatoslices",    new List<string> { "ambil", "potong",   "simpan" } },
        { "meatpattycooked", new List<string> { "ambil", "panggang", "simpan" } },
        { "bread",           new List<string> { "ambil", "simpan"             } },
        { "cheeseslices",    new List<string> { "ambil", "potong",   "simpan" } },
    };

    // Bahan mentah + olahan → nama tampilan, dipakai untuk validasi urutan saat ambil di lemari
    private static readonly Dictionary<string, string> allSoToBahan = new Dictionary<string, string>()
    {
        { "meatpattyuncooked", "daging" },
        { "meatpattycooked",   "daging" },
        { "cabbage",           "kol"    },
        { "cabbageslices",     "kol"    },
        { "tomato",            "tomat"  },
        { "tomatoslices",      "tomat"  },
        { "cheeseblock",       "keju"   },
        { "cheeseslices",      "keju"   },
        { "bread",             "roti"   },
    };

    private void Awake() => Instance = this;

    private void Start()
    {
        ifButton?.onClick.AddListener(() => SpawnBlock("if"));
        aksiButton?.onClick.AddListener(() => SpawnBlock("aksi"));
        runButton?.onClick.AddListener(CheckCode);
        clearButton?.onClick.AddListener(ClearBlocks);

        Player.Instance.OnPickedSomething += OnPlayerPickedSomething;
        Player.Instance.OnPlacedSomething += OnPlayerPlacedSomething;

        Player.Instance.canMove = false;
        outputText.enableAutoSizing = true;
        outputText.fontSizeMin = 8;
        outputText.fontSizeMax = 30;
        outputText.text = "Tunggu resep muncul...";
    }

    private void OnDestroy()
    {
        if (Player.Instance != null)
        {
            Player.Instance.OnPickedSomething -= OnPlayerPickedSomething;
            Player.Instance.OnPlacedSomething -= OnPlayerPlacedSomething;
        }
        DetachPlate();
    }

    // ═══════════════════════════════════════════════════════════════
    //  PLAYER EVENTS — setelah aksi selesai, minta input blok berikutnya
    // ═══════════════════════════════════════════════════════════════

    private void OnPlayerPickedSomething(object sender, System.EventArgs e)
    {
        KitchenObject held = Player.Instance.GetKitchenObject();
        if (held == null) return;

        PlateKitchenObject plate = held.GetComponent<PlateKitchenObject>();

        if (plate != null)
        {
            // Mulai pantau urutan bahan yang disusun ke piring ini
            if (plate != currentPlate)
            {
                DetachPlate();
                currentPlate  = plate;
                plateAddIdx   = plate.GetKitchenObjectSOList().Count;
                plateOrderOk  = true;
                currentPlate.OnIngredientAdded += OnIngredientAddedToPlate;
            }

            if (!IsPlatePickupOnTime())
            {
                ShowOrderWarning(PesanPiringTerlaluCepat());
                return; // jangan lock — biarkan player bebas gerak (mis. buang ke tempat sampah)
            }
        }
        else if (!IsIngredientPickupInOrder(held.GetKitchenObjectSO()))
        {
            return; // pesan & nyawa sudah ditangani di dalam, jangan lock supaya bisa dibuang ke tempat sampah
        }

        if (expectedRows.Count == 0 || currentStep < 2) return;

        string lastAksi = expectedRows[currentStep - 1].text;

        // Hanya lock kalau pickup ini benar-benar menyelesaikan aksi "ambil ..." yang sedang ditunggu.
        // Aksi lain (potong/panggang/simpan) ditangani langsung oleh counter masing-masing, dan
        // "simpan bahan di piring" butuh banyak pickup — jangan lock di tengah proses/saat mengulang.
        if (!lastAksi.StartsWith("ambil ")) return;

        LockForNextInput();
    }

    private void OnIngredientAddedToPlate(object sender, PlateKitchenObject.OnIngredientAddedEventArgs e)
    {
        string soName = e.kitchenObjectSO.name.ToLower();
        if (!allSoToBahan.TryGetValue(soName, out string addedBahan)) return;
        if (plateAddIdx >= bahanOrder.Count) return;

        if (addedBahan != bahanOrder[plateAddIdx])
        {
            ShowOrderWarning(PesanSalahPiring());
            plateOrderOk = false;
        }

        plateAddIdx++;

        // Semua bahan sudah tersusun benar di piring ini — baru sekarang lock untuk langkah berikutnya
        bool platePenuhDanBenar = plateOrderOk && plateAddIdx >= bahanOrder.Count;
        bool sedangTungguSimpanPiring = expectedRows.Count > 0 && currentStep >= 2
                                      && expectedRows[currentStep - 1].text == "simpan bahan di piring";

        if (platePenuhDanBenar && sedangTungguSimpanPiring)
            LockForNextInput();
    }

    private void DetachPlate()
    {
        if (currentPlate != null)
        {
            currentPlate.OnIngredientAdded -= OnIngredientAddedToPlate;
            currentPlate = null;
        }
    }

    private void OnPlayerPlacedSomething(object sender, System.EventArgs e)
    {
        if (expectedRows.Count == 0 || currentStep < 2) return;

        string lastAksi = expectedRows[currentStep - 1].text;
        if (lastAksi == "simpan di counter")
            LockForNextInput();
    }

    // ═══════════════════════════════════════════════════════════════
    //  SPAWN BLOK
    // ═══════════════════════════════════════════════════════════════

    private void SpawnBlock(string type)
    {
        GameObject prefab = type == "if" ? ifBlockPrefab : aksiBlockPrefab;
        if (prefab == null)
        {
            Debug.LogWarning($"[PseudoCodeChecker] Prefab '{type}' belum di-assign!");
            return;
        }

        GameObject block = Instantiate(prefab, areaSusun);

        Button deleteBtn = block.transform.Find("Button")?.GetComponent<Button>();
        if (deleteBtn != null)
            deleteBtn.onClick.AddListener(() => Destroy(block));
    }

    private void ClearBlocks()
    {
        for (int i = areaSusun.childCount - 1; i >= 0; i--)
            Destroy(areaSusun.GetChild(i).gameObject);
    }

    // ═══════════════════════════════════════════════════════════════
    //  BUILD STEP LIST — dipanggil DeliveryManager saat resep baru
    // ═══════════════════════════════════════════════════════════════

    public void BuildStepList()
    {
        expectedRows.Clear();
        stepBahanIndex.Clear();
        bahanOrder.Clear();
        currentStep   = 0;
        wrongAttempts = 0;
        plateAddIdx   = 0;
        plateOrderOk  = true;
        DetachPlate();
        ClearBlocks();

        List<RecipeSO> waiting = DeliveryManager.Instance.GetWaitingRecipeSOList();
        if (waiting.Count <= 0) return;
        RecipeSO recipe = waiting[0];

        List<string> ingredients = new List<string>();
        foreach (KitchenObjectSO so in recipe.kitchenObjectSOList)
        {
            string n = so.name.ToLower();
            if (ingredientDisplayName.ContainsKey(n))
                ingredients.Add(n);
        }

        for (int i = 0; i < ingredients.Count; i++)
        {
            string soName      = ingredients[i];
            string display     = ingredientDisplayName[soName];
            List<string> acts  = ingredientActions[soName];
            string prevDisplay = i > 0 ? ingredientDisplayName[ingredients[i - 1]] : "";

            bahanOrder.Add(display);

            for (int j = 0; j < acts.Count; j++)
            {
                string act = acts[j];

                if (act == "ambil")
                {
                    string cond = i == 0 ? "menu muncul" : prevDisplay + " selesai";
                    expectedRows.Add(("if",   cond));
                    expectedRows.Add(("aksi", "ambil " + display));
                    stepBahanIndex.Add(i);
                }
                else if (act == "potong")
                {
                    expectedRows.Add(("if",   "sudah ambil " + display));
                    expectedRows.Add(("aksi", "potong " + display));
                    stepBahanIndex.Add(i);
                }
                else if (act == "panggang")
                {
                    expectedRows.Add(("if",   "sudah ambil " + display));
                    expectedRows.Add(("aksi", "panggang " + display));
                    stepBahanIndex.Add(i);
                }
                else if (act == "simpan")
                {
                    string prevAct = acts[j - 1];
                    string cond = prevAct == "potong"   ? display + " sudah dipotong"
                                : prevAct == "panggang" ? display + " sudah dipanggang"
                                :                         "sudah ambil " + display;
                    expectedRows.Add(("if",   cond));
                    expectedRows.Add(("aksi", "simpan di counter"));
                    stepBahanIndex.Add(i);
                }
            }
        }

        expectedRows.Add(("if",   "bahan selesai"));
        expectedRows.Add(("aksi", "ambil piring"));
        stepBahanIndex.Add(-1);
        expectedRows.Add(("if",   "piring sudah siap"));
        expectedRows.Add(("aksi", "simpan bahan di piring"));
        stepBahanIndex.Add(-1);
        expectedRows.Add(("if",   "menu sudah siap"));
        expectedRows.Add(("aksi", "berikan ke pelanggan"));
        stepBahanIndex.Add(-1);

        int total = expectedRows.Count / 2;
        outputText.text = $"Langkah 1 dari {total}\nTambahkan blok IF dan AKSI!";
    }

    // ═══════════════════════════════════════════════════════════════
    //  VALIDASI — per langkah (1 IF + 1 AKSI)
    // ═══════════════════════════════════════════════════════════════

    public void CheckCode()
    {
        if (expectedRows.Count == 0) { BuildStepList(); return; }
        if (currentStep >= expectedRows.Count) return;

        int childCount = areaSusun.childCount;

        // Harus tepat 2 blok: 1 IF + 1 AKSI
        if (childCount != 2)
        {
            outputText.text = $"Pasang tepat 1 blok IF dan 1 blok AKSI!\n(Sekarang ada {childCount} blok)";
            return;
        }

        Transform child0 = areaSusun.GetChild(0);
        Transform child1 = areaSusun.GetChild(1);

        string tag0  = child0.tag.ToLower();
        string text0 = child0.GetComponentInChildren<TMP_InputField>()?.text.ToLower().Trim() ?? "";
        string tag1  = child1.tag.ToLower();
        string text1 = child1.GetComponentInChildren<TMP_InputField>()?.text.ToLower().Trim() ?? "";

        bool ifOk   = tag0 == expectedRows[currentStep].type   && text0 == expectedRows[currentStep].text;
        bool aksiOk = tag1 == expectedRows[currentStep + 1].type && text1 == expectedRows[currentStep + 1].text;

        if (ifOk && aksiOk)
        {
            wrongAttempts = 0;
            string aksiDikonfirmasi = expectedRows[currentStep + 1].text;
            currentStep += 2;
            ClearBlocks();

            bool semuaSelesai = currentStep >= expectedRows.Count;
            outputText.text = semuaSelesai
                ? "Semua selesai! Hebat!"
                : "Benar! Karakter sedang melakukan aksinya...";

            if (PlayerAutoActionLevel2.Instance != null)
                PlayerAutoActionLevel2.Instance.ExecuteAksi(aksiDikonfirmasi);
            else
                Player.Instance.canMove = true; // fallback manual selama auto-executor belum dipasang di scene
        }
        else
        {
            wrongAttempts++;
            if (SoundManager.Instance != null) SoundManager.Instance.PlayWrongOrderSound();
            KitchenGameManager.Instance.LoseLife();

            string hint;
            if (!ifOk)
                hint = wrongAttempts < 3
                    ? "Kondisi IF salah. Bahan apa yang dicek dan kondisinya bagaimana?"
                    : "Amati dapur. Kondisi bahan mana yang harus terpenuhi?";
            else
                hint = wrongAttempts < 3
                    ? "Kondisi benar, aksi salah. Apa yang dilakukan jika kondisi itu terpenuhi?"
                    : "Pikirkan: setelah kondisi terpenuhi, apa yang terjadi pada bahan itu?";

            if (wrongAttempts >= 3) wrongAttempts = 0;

            outputText.text = hint + $" | Nyawa: {KitchenGameManager.Instance.GetLives()}/5";
        }
    }

    // ═══════════════════════════════════════════════════════════════
    //  PUBLIC HELPERS — dipanggil counter/stove/dll
    // ═══════════════════════════════════════════════════════════════

    public void LockForNextInput()
    {
        if (currentStep >= expectedRows.Count)
        {
            outputText.text = "Semua langkah selesai!";
            return;
        }

        Player.Instance.canMove = false;
        int stepNum = currentStep / 2 + 1;
        int total   = expectedRows.Count / 2;
        outputText.text = $"Langkah {stepNum} dari {total}\nTambahkan blok IF dan AKSI!";
    }

    // Rekonstruksi format lama "if X then Y" untuk kompatibilitas ClearCounter
    public string GetLastCompletedStep()
    {
        if (currentStep < 2) return "";
        string cond = expectedRows[currentStep - 2].text;
        string aksi = expectedRows[currentStep - 1].text;
        return $"if {cond} then {aksi}";
    }

    public void ShowWrongActionFeedback()
    {
        outputText.text = "Aksi tidak sesuai blok kode!\n"
                        + $"Nyawa: {KitchenGameManager.Instance.GetLives()}/5";
    }

    // Dipakai PlayerAutoActionLevel2 untuk tahu urutan bahan saat menyusun ke piring.
    public IReadOnlyList<string> GetBahanOrder() => bahanOrder;

    // ═══════════════════════════════════════════════════════════════
    //  VALIDASI URUTAN FISIK — paritas dengan pesan Level "nested IF"
    // ═══════════════════════════════════════════════════════════════

    private void ShowOrderWarning(string pesan)
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayWrongOrderSound();
        KitchenGameManager.Instance.LoseLife();
        outputText.text = pesan + $"\nNyawa: {KitchenGameManager.Instance.GetLives()}/5";
    }

    private string PesanBahanTidakDiResep() =>
        "Perhatian! Bahan ini tidak ada dalam resep. " +
        "Cek kembali resep yang muncul dan ambil hanya bahan yang dibutuhkan.";

    private string PesanBelumGiliran() =>
        "Perhatian! Bahan ini belum waktunya diambil. " +
        "Dalam nested IF, setiap kondisi diperiksa secara berurutan. " +
        "Analisis kembali langkah mana yang harus diselesaikan terlebih dahulu.";

    private string PesanBahanSudahAda() =>
        "Perhatian! Bahan ini sudah tersedia di dapur. " +
        "Perhatikan bahan yang sudah ada sebelum mengambil dari lemari.";

    private string PesanPiringTerlaluCepat() =>
        "Perhatian! Belum semua bahan siap. " +
        "Selesaikan seluruh proses bahan terlebih dahulu sebelum mengambil piring.";

    private string PesanSalahPiring() =>
        "Perhatian! Urutan bahan di piring salah. " +
        "Buang piring dan ambil kembali bahan dari lemari sesuai urutan yang benar.";

    // Index bahanOrder untuk pasangan IF-AKSI yang BARU SAJA dikonfirmasi benar
    // (itulah aksi fisik yang sedang harus dilakukan player sekarang). -1 = belum ada / tahap piring.
    private int GetCurrentTargetBahanIndex()
    {
        if (currentStep < 2) return -1;
        int pairIdx = currentStep / 2 - 1;
        if (pairIdx < 0 || pairIdx >= stepBahanIndex.Count) return -1;
        return stepBahanIndex[pairIdx];
    }

    // Dipanggil CuttingCounter/StoveCounter/ClearCounter sebelum mengunci input.
    // True kalau kita sudah lewat semua pseudocode per-bahan (di tahap "ambil/simpan bahan di piring")
    // — artinya aksi potong/panggang/simpan di counter yang terjadi sekarang pasti bagian dari
    // MENGULANG bahan yang salah, bukan langkah pseudocode yang sedang ditunggu. Jangan dikunci.
    public bool IsInPlateAssemblyPhase() => GetCurrentTargetBahanIndex() < 0;

    // Cek apakah bahan yang sama sudah ada di dapur (selain yang baru dipegang player)
    private bool AdaBahanDuplikat(string bahan, KitchenObject held)
    {
        foreach (KitchenObject ko in FindObjectsOfType<KitchenObject>())
        {
            if (ko == held) continue;
            string soName = ko.GetKitchenObjectSO().name.ToLower();
            if (allSoToBahan.TryGetValue(soName, out string koBahan) && koBahan == bahan)
                return true;
        }
        return false;
    }

    // Dipanggil saat player pegang bahan (dari lemari, counter, cutting board, atau stove) —
    // cek apakah bahan itu sesuai urutan resep yang sedang berjalan. Return false = pelanggaran (sudah ditampilkan pesannya).
    private bool IsIngredientPickupInOrder(KitchenObjectSO so)
    {
        if (bahanOrder.Count == 0) return true;

        string soName = so.name.ToLower();
        if (!allSoToBahan.TryGetValue(soName, out string actualBahan)) return true; // bukan bahan yang divalidasi

        int actualIdx = bahanOrder.IndexOf(actualBahan);

        // Bahan tidak ada dalam resep sama sekali
        if (actualIdx < 0)
        {
            ShowOrderWarning(PesanBahanTidakDiResep());
            return false;
        }

        // Bahan ada di resep tapi belum giliran
        int targetIdx = GetCurrentTargetBahanIndex();
        if (targetIdx >= 0 && actualIdx > targetIdx)
        {
            ShowOrderWarning(PesanBelumGiliran());
            return false;
        }

        // Bahan sudah ada di dapur — jangan ambil lagi dari lemari
        if (AdaBahanDuplikat(actualBahan, Player.Instance.GetKitchenObject()))
        {
            ShowOrderWarning(PesanBahanSudahAda());
            return false;
        }

        return true;
    }

    // Dipanggil saat player pegang piring — cek apakah semua bahan sudah selesai diproses.
    private bool IsPlatePickupOnTime()
    {
        if (expectedRows.Count == 0) return true;

        int platePairIdx = -1;
        for (int i = 0; i < expectedRows.Count; i += 2)
        {
            if (expectedRows[i + 1].text == "ambil piring") { platePairIdx = i / 2; break; }
        }
        if (platePairIdx < 0) return true;

        // Pasangan yang baru saja dikonfirmasi benar (aksi fisik yang seharusnya sedang dilakukan)
        int lastConfirmedPairIdx = currentStep / 2 - 1;
        return lastConfirmedPairIdx >= platePairIdx;
    }
}
