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
    }

    // ═══════════════════════════════════════════════════════════════
    //  PLAYER EVENTS — setelah aksi selesai, minta input blok berikutnya
    // ═══════════════════════════════════════════════════════════════

    private void OnPlayerPickedSomething(object sender, System.EventArgs e)
    {
        if (expectedRows.Count == 0 || currentStep < 2) return;

        string lastAksi = expectedRows[currentStep - 1].text;
        if (lastAksi.Contains("panggang")) return; // ditangani StoveCounter

        LockForNextInput();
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
        currentStep   = 0;
        wrongAttempts = 0;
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

            for (int j = 0; j < acts.Count; j++)
            {
                string act = acts[j];

                if (act == "ambil")
                {
                    string cond = i == 0 ? "menu muncul" : prevDisplay + " selesai";
                    expectedRows.Add(("if",   cond));
                    expectedRows.Add(("aksi", "ambil " + display));
                }
                else if (act == "potong")
                {
                    expectedRows.Add(("if",   "sudah ambil " + display));
                    expectedRows.Add(("aksi", "potong " + display));
                }
                else if (act == "panggang")
                {
                    expectedRows.Add(("if",   "sudah ambil " + display));
                    expectedRows.Add(("aksi", "panggang " + display));
                }
                else if (act == "simpan")
                {
                    string prevAct = acts[j - 1];
                    string cond = prevAct == "potong"   ? display + " sudah dipotong"
                                : prevAct == "panggang" ? display + " sudah dipanggang"
                                :                         "sudah ambil " + display;
                    expectedRows.Add(("if",   cond));
                    expectedRows.Add(("aksi", "simpan di counter"));
                }
            }
        }

        expectedRows.Add(("if",   "bahan selesai"));
        expectedRows.Add(("aksi", "ambil piring"));
        expectedRows.Add(("if",   "piring sudah siap"));
        expectedRows.Add(("aksi", "simpan bahan di piring"));
        expectedRows.Add(("if",   "menu sudah siap"));
        expectedRows.Add(("aksi", "berikan ke pelanggan"));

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
            currentStep  += 2;
            ClearBlocks();

            string feedback = currentStep >= expectedRows.Count
                ? "Semua selesai! Hebat!"
                : "Benar! Sekarang lakukan aksinya!";

            outputText.text = feedback;
            Player.Instance.canMove = true;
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
}
