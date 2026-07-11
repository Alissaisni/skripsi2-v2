using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class RandomOrderManager : MonoBehaviour
{
    public static RandomOrderManager Instance { get; private set; }

    [Header("UI Urutan (opsional)")]
    [SerializeField] private GameObject orderPanel;
    [SerializeField] private TMP_Text   orderText;

    [Header("Processed KitchenObjectSOs — untuk deteksi selesai")]
    [SerializeField] private KitchenObjectSO meatPattyCooked;
    [SerializeField] private KitchenObjectSO cheeseSlices;
    [SerializeField] private KitchenObjectSO tomatoSlices;
    [SerializeField] private KitchenObjectSO cabbageSlices;
    [SerializeField] private KitchenObjectSO breadSO;

    // SO name resep (processed) → bahan
    private static readonly Dictionary<string, string> soToName = new Dictionary<string, string>
    {
        { "meatpattycooked", "daging" },
        { "bread",           "roti"   },
        { "cheeseslices",    "keju"   },
        { "tomatoslices",    "tomat"  },
        { "cabbageslices",   "kol"    },
    };

    // Semua SO name (raw + processed) → bahan untuk deteksi pickup
    private static readonly Dictionary<string, string> allSoToBahan = new Dictionary<string, string>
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

    // ── State ─────────────────────────────────────────────────────────────────

    private List<string>       bahanOrder   = new List<string>();
    private int                currentIndex = 0;
    private PlateKitchenObject currentPlate = null;
    private int                plateAddIdx  = 0;
    private bool               wasHoldingObject = false;

    private AudioSource wrongOrderAudio;

    private void Awake()
    {
        Instance = this;
        wrongOrderAudio = gameObject.AddComponent<AudioSource>();
        wrongOrderAudio.spatialBlend = 0f;      // 2D — tidak terpengaruh posisi
        wrongOrderAudio.volume = 1f;
        wrongOrderAudio.playOnAwake = false;
        wrongOrderAudio.clip = Resources.Load<AudioClip>("SFX_delivery_fail01");
    }

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    private void Start()
    {
        if (orderPanel != null) orderPanel.SetActive(false);
        DeliveryManager.Instance.OnRecipeSpawned   += OnRecipeSpawned;
        DeliveryManager.Instance.OnRecipeCompleted += OnRecipeCompleted;
    }

    private void OnDestroy()
    {
        if (DeliveryManager.Instance != null)
        {
            DeliveryManager.Instance.OnRecipeSpawned   -= OnRecipeSpawned;
            DeliveryManager.Instance.OnRecipeCompleted -= OnRecipeCompleted;
        }
        DetachPlate();
    }

    // ── Recipe events ─────────────────────────────────────────────────────────

    private void OnRecipeSpawned(object sender, System.EventArgs e)
    {
        StopAllCoroutines();
        DetachPlate();
        BuildBahanOrder();
        currentIndex = 0;
        plateAddIdx  = 0;
        SkipDoneBahan();
        UpdateOrderUI();
        StartCoroutine(CheckCompletionLoop());
    }

    private void OnRecipeCompleted(object sender, System.EventArgs e)
    {
        StopAllCoroutines();
        DetachPlate();
        if (orderPanel != null) orderPanel.SetActive(false);
        bahanOrder.Clear();
        currentIndex = 0;
        plateAddIdx  = 0;
    }

    // ── Update: deteksi pickup ────────────────────────────────────────────────

    private void Update()
    {
        if (bahanOrder.Count == 0) return;

        bool isHolding = Player.Instance.HasKitchenObject();

        if (isHolding && !wasHoldingObject)
        {
            KitchenObject held = Player.Instance.GetKitchenObject();
            var plate = held.GetComponent<PlateKitchenObject>();

            if (plate != null)
                HandlePlatePickup(plate);
            else
                HandleIngredientPickup(held.GetKitchenObjectSO());
        }

        wasHoldingObject = isHolding;
    }

    // ── Plate pickup ──────────────────────────────────────────────────────────

    private void HandlePlatePickup(PlateKitchenObject plate)
    {
        if (!AllIngredientsReady())
        {
            ShowWarning(PesanPiringTerlaluCepat());
            KitchenGameManager.Instance.LoseLife();
            return;
        }

        if (currentPlate != plate)
        {
            DetachPlate();
            currentPlate = plate;
            plateAddIdx  = plate.GetKitchenObjectSOList().Count;
            currentPlate.OnIngredientAdded += OnIngredientAddedToPlate;
        }
    }

    // ── Ingredient pickup ─────────────────────────────────────────────────────

    private void HandleIngredientPickup(KitchenObjectSO so)
    {
        string soName = so.name.ToLower();
        if (!allSoToBahan.TryGetValue(soName, out string heldBahan)) return;

        int heldIdx = bahanOrder.IndexOf(heldBahan);

        // Bahan tidak ada dalam resep
        if (heldIdx < 0)
        {
            ShowWarning(PesanBahanTidakDiResep());
            KitchenGameManager.Instance.LoseLife();
            return;
        }

        // Bahan ada di resep tapi belum giliran
        if (heldIdx > currentIndex)
        {
            ShowWarning(PesanBelumGiliran());
            KitchenGameManager.Instance.LoseLife();
            return;
        }

        // Bahan sudah ada di dapur — jangan ambil lagi dari lemari
        if (AdaBahanDuplikat(heldBahan))
        {
            ShowWarning(PesanBahanSudahAda());
            KitchenGameManager.Instance.LoseLife();
        }
    }

    // ── Urutan bahan di piring ────────────────────────────────────────────────

    private void OnIngredientAddedToPlate(object sender, PlateKitchenObject.OnIngredientAddedEventArgs e)
    {
        string soName = e.kitchenObjectSO.name.ToLower();
        if (!allSoToBahan.TryGetValue(soName, out string addedBahan)) return;
        if (plateAddIdx >= bahanOrder.Count) return;

        if (addedBahan != bahanOrder[plateAddIdx])
        {
            ShowWarning(PesanSalahPiring());
            KitchenGameManager.Instance.LoseLife();
        }

        plateAddIdx++;
    }

    // ── Helper ────────────────────────────────────────────────────────────────

    private bool AllIngredientsReady() => currentIndex >= bahanOrder.Count;

    private void DetachPlate()
    {
        if (currentPlate != null)
        {
            currentPlate.OnIngredientAdded -= OnIngredientAddedToPlate;
            currentPlate = null;
        }
    }

    private void ShowWarning(string pesan)
    {
        if (RandomInstruksiUI.Instance != null)
            RandomInstruksiUI.Instance.ShowMessage(pesan);

        if (wrongOrderAudio != null && wrongOrderAudio.clip != null)
            wrongOrderAudio.Play();
    }

    private string PesanBahanTidakDiResep() =>
        "Perhatian! Bahan ini tidak ada dalam resep. " +
        "Cek kembali resep yang muncul dan ambil hanya bahan yang dibutuhkan.\n" +
        "Tekan C untuk lanjut.";

    private string PesanBelumGiliran() =>
        "Perhatian! Bahan ini belum waktunya diambil. " +
        "Dalam nested IF, setiap kondisi diperiksa secara berurutan. " +
        "Analisis kembali langkah mana yang harus diselesaikan terlebih dahulu.\n" +
        "Tekan C untuk lanjut.";

    private string PesanBahanSudahAda() =>
        "Perhatian! Bahan ini sudah tersedia di dapur. " +
        "Perhatikan bahan yang sudah ada sebelum mengambil dari lemari.\n" +
        "Tekan C untuk lanjut.";

    private string PesanPiringTerlaluCepat() =>
        "Perhatian! Belum semua bahan siap. " +
        "Selesaikan seluruh proses bahan terlebih dahulu sebelum mengambil piring.\n" +
        "Tekan C untuk lanjut.";

    private string PesanSalahPiring() =>
        "Perhatian! Urutan bahan di piring salah. " +
        "Buang piring dan ambil kembali bahan dari lemari sesuai urutan yang benar.\n" +
        "Tekan C untuk lanjut.";

    // Cek apakah bahan yang sama sudah ada di dapur (selain yang dipegang player)
    private bool AdaBahanDuplikat(string bahan)
    {
        KitchenObject held = Player.Instance.GetKitchenObject();
        foreach (KitchenObject ko in FindObjectsOfType<KitchenObject>())
        {
            if (ko == held) continue;
            string soName = ko.GetKitchenObjectSO().name.ToLower();
            if (allSoToBahan.TryGetValue(soName, out string koBahan) && koBahan == bahan)
                return true;
        }
        return false;
    }

    // ── Build urutan dari resep ───────────────────────────────────────────────

    private void BuildBahanOrder()
    {
        bahanOrder.Clear();
        var waitingRecipes = DeliveryManager.Instance?.GetWaitingRecipeSOList();
        if (waitingRecipes == null || waitingRecipes.Count == 0) return;

        foreach (KitchenObjectSO ingredient in waitingRecipes[0].kitchenObjectSOList)
        {
            string name = ingredient.name.ToLower();
            if (soToName.ContainsKey(name))
                bahanOrder.Add(soToName[name]);
        }
        Debug.Log($"[OrderManager] urutan: {string.Join(" → ", bahanOrder)}");
    }

    // ── Skip bahan kondisi 2 (sudah siap saat resep muncul) ──────────────────

    private void SkipDoneBahan()
    {
        while (currentIndex < bahanOrder.Count && IsBahanDone(bahanOrder[currentIndex]))
            currentIndex++;
    }

    // ── Polling: cek bahan selesai diproses ──────────────────────────────────

    private IEnumerator CheckCompletionLoop()
    {
        while (currentIndex < bahanOrder.Count)
        {
            yield return new WaitForSeconds(0.5f);
            if (IsBahanDone(bahanOrder[currentIndex]))
            {
                currentIndex++;
                SkipDoneBahan();
                UpdateOrderUI();
            }
        }
        if (orderPanel != null) orderPanel.SetActive(false);
    }

    private bool IsBahanDone(string bahan)
    {
        KitchenObjectSO target = GetProcessedSO(bahan);
        if (target == null) return false;
        foreach (KitchenObject ko in FindObjectsOfType<KitchenObject>())
            if (ko.GetKitchenObjectSO() == target) return true;
        return false;
    }

    private KitchenObjectSO GetProcessedSO(string bahan) => bahan switch
    {
        "daging" => meatPattyCooked,
        "keju"   => cheeseSlices,
        "tomat"  => tomatoSlices,
        "kol"    => cabbageSlices,
        "roti"   => breadSO,
        _        => null
    };

    private void UpdateOrderUI()
    {
        if (orderPanel == null) return;
        if (currentIndex >= bahanOrder.Count) { orderPanel.SetActive(false); return; }
        orderPanel.SetActive(true);
        orderText.text = "Kerjakan dulu:\n" + bahanOrder[currentIndex].ToUpper();
    }
}
