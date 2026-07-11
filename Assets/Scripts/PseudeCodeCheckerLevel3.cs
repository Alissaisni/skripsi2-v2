using TMPro;
using UnityEngine;
using System.Collections.Generic;

public class PseudoCodeCheckerLevel3 : MonoBehaviour
{
    public static PseudoCodeCheckerLevel3 Instance { get; private set; }

    [SerializeField] private TMP_InputField ifInputField;
    [SerializeField] private TMP_Dropdown   kategoriDropdown;
    [SerializeField] private TMP_Dropdown   kondisiDropdown;
    [SerializeField] private TMP_InputField thenInputField;
    [SerializeField] private TMP_Dropdown   ifAksiDropdown;
    [SerializeField] private TMP_InputField elseInputField;
    [SerializeField] private TMP_Dropdown   elseAksiDropdown;
    [SerializeField] private TMP_Text       outputText;
    [SerializeField] private TMP_Text       labelIf;
    [SerializeField] private TMP_Text       labelThen;
    [SerializeField] private TMP_Text       labelElse;

    private int currentStep = 0;
    private List<string[]> currentStepList = new List<string[]>();

    // ─── Data dropdown ────────────────────────────────────────────────────────

    private const string PlaceholderKategori = "Bahan";
    private const string PlaceholderKondisi  = "Kondisi";
    private const string PlaceholderAksi     = "Aksi";

    private static readonly Color ColorPlaceholder = new Color(0.6f, 0.6f, 0.6f, 1f);
    private static readonly Color ColorNormal      = new Color(0.1f, 0.1f, 0.1f, 1f);

    private static readonly List<string> kategoriOptions = new List<string>()
    {
        "Bahan", "daging", "tomat", "kol", "keju", "roti", "piring", "bahan"
    };

    // Tidak ada lagi langkah akhir — semua sudah punya kondisi dropdown
    private static readonly HashSet<string> langkahAkhir = new HashSet<string>();

    private static readonly Dictionary<string, List<string>> kondisiPerBahan = new Dictionary<string, List<string>>()
    {
        { "daging", new List<string> { "Kondisi", "belum ada", "belum matang", "sudah matang"     } },
        { "tomat",  new List<string> { "Kondisi", "belum ada", "belum dipotong", "sudah dipotong" } },
        { "kol",    new List<string> { "Kondisi", "belum ada", "belum dipotong", "sudah dipotong" } },
        { "keju",   new List<string> { "Kondisi", "belum ada", "belum dipotong", "sudah dipotong" } },
        { "roti",   new List<string> { "Kondisi", "belum ada", "sudah ada"                        } },
        { "piring", new List<string> { "Kondisi", "sudah diambil"                                 } },
        { "bahan",  new List<string> { "Kondisi", "sudah siap", "lengkap di piring" } },
    };

    private static readonly Dictionary<string, List<string>> aksiPerKategori = new Dictionary<string, List<string>>()
    {
        { "daging", new List<string> { "Aksi", "ambil di lemari", "panggang daging",      "lanjut ke bahan berikutnya", "siapkan bahan dulu"         } },
        { "tomat",  new List<string> { "Aksi", "ambil di lemari", "potong tomat",          "lanjut ke bahan berikutnya", "siapkan bahan dulu"         } },
        { "kol",    new List<string> { "Aksi", "ambil di lemari", "potong kol",            "lanjut ke bahan berikutnya", "siapkan bahan dulu"         } },
        { "keju",   new List<string> { "Aksi", "ambil di lemari", "potong keju",           "lanjut ke bahan berikutnya", "siapkan bahan dulu"         } },
        { "roti",   new List<string> { "Aksi", "ambil di lemari", "lanjut ke bahan berikutnya", "siapkan bahan dulu"                                  } },
        { "piring", new List<string> { "Aksi", "simpan bahan di piring", "ambil piring dulu"                                                          } },
        { "bahan",  new List<string> { "Aksi", "ambil piring", "simpan bahan di piring", "antar ke pelanggan", "siapkan bahan dulu", "simpan bahan di piring dulu" } },
    };

    // ─── Lifecycle ────────────────────────────────────────────────────────────

    private void Awake() => Instance = this;

    private void SetLabel(TMP_Text label, string text)
    {
        if (label == null) return;
        label.text = text;
        label.enableAutoSizing = false;
        label.fontSize = 22;
        label.alignment = TMPro.TextAlignmentOptions.Center;
    }

    private void Start()
    {
        outputText.enableAutoSizing = true;
        outputText.fontSizeMin = 8;
        outputText.fontSizeMax = 30;

        SetLabel(labelIf,   "IF");
        SetLabel(labelThen, "THEN");
        SetLabel(labelElse, "ELSE");

        kategoriDropdown.ClearOptions();
        kategoriDropdown.AddOptions(kategoriOptions);
        kategoriDropdown.onValueChanged.AddListener(OnKategoriChanged);
        kategoriDropdown.onValueChanged.AddListener(_ => RefreshColor(kategoriDropdown, PlaceholderKategori));

        kondisiDropdown.onValueChanged.AddListener(_ => RefreshColor(kondisiDropdown, PlaceholderKondisi));
        ifAksiDropdown.onValueChanged.AddListener(_ => RefreshColor(ifAksiDropdown, PlaceholderAksi));
        elseAksiDropdown.onValueChanged.AddListener(_ => RefreshColor(elseAksiDropdown, PlaceholderAksi));

        kondisiDropdown.ClearOptions();
        kondisiDropdown.AddOptions(new List<string> { PlaceholderKondisi });
        kondisiDropdown.gameObject.SetActive(true);

        ifAksiDropdown.ClearOptions();
        ifAksiDropdown.AddOptions(new List<string> { PlaceholderAksi });

        elseAksiDropdown.ClearOptions();
        elseAksiDropdown.AddOptions(new List<string> { PlaceholderAksi });

        SetCaptionColor(kategoriDropdown,  true);
        SetCaptionColor(kondisiDropdown,   true);
        SetCaptionColor(ifAksiDropdown,    true);
        SetCaptionColor(elseAksiDropdown,  true);

        ResizeTemplate(kategoriDropdown,  300f);
        ResizeTemplate(kondisiDropdown,   300f);
        ResizeTemplate(ifAksiDropdown,    300f);
        ResizeTemplate(elseAksiDropdown,  300f);

        DisableInput();
    }

    // ─── Kategori berubah → filter kondisi & aksi ─────────────────────────────

    private void OnKategoriChanged(int index)
    {
        string kategori = kategoriDropdown.options[index].text;

        // Belum pilih kategori — lock semua dropdown lain
        if (kategori == PlaceholderKategori)
        {
            kondisiDropdown.interactable = false;
            kondisiDropdown.value        = 0;
            ifAksiDropdown.interactable  = false;
            ifAksiDropdown.value         = 0;
            elseAksiDropdown.interactable = false;
            elseAksiDropdown.value        = 0;
            return;
        }

        bool isAkhir = langkahAkhir.Contains(kategori);

        // Kondisi dropdown: tampil & aktif hanya untuk bahan (bukan langkah akhir)
        kondisiDropdown.gameObject.SetActive(!isAkhir);
        kondisiDropdown.interactable = !isAkhir;
        if (!isAkhir && kondisiPerBahan.ContainsKey(kategori))
        {
            kondisiDropdown.ClearOptions();
            kondisiDropdown.AddOptions(kondisiPerBahan[kategori]);
            kondisiDropdown.value = 0;
        }

        // Aksi dropdown: aktif setelah kategori dipilih
        if (aksiPerKategori.ContainsKey(kategori))
        {
            ifAksiDropdown.ClearOptions();
            ifAksiDropdown.AddOptions(aksiPerKategori[kategori]);
            ifAksiDropdown.value         = 0;
            ifAksiDropdown.interactable  = true;

            elseAksiDropdown.ClearOptions();
            elseAksiDropdown.AddOptions(aksiPerKategori[kategori]);
            elseAksiDropdown.value        = 0;
            elseAksiDropdown.interactable = true;
        }

        SetCaptionColor(kategoriDropdown, false);
        SetCaptionColor(kondisiDropdown,  true);
        SetCaptionColor(ifAksiDropdown,   true);
        SetCaptionColor(elseAksiDropdown, true);
    }

    private void ResizeTemplate(TMP_Dropdown dropdown, float height)
    {
        if (dropdown.template == null) return;
        dropdown.template.sizeDelta = new Vector2(dropdown.template.sizeDelta.x, height);

        Transform item = dropdown.template.Find("Viewport/Content/Item");
        if (item == null) return;

        RectTransform itemRect = item.GetComponent<RectTransform>();
        if (itemRect != null)
            itemRect.sizeDelta = new Vector2(itemRect.sizeDelta.x, 40f);

        TMP_Text label = item.Find("Item Label")?.GetComponent<TMP_Text>();
        if (label != null)
            label.fontSize = 18f;
    }

    private void SetCaptionColor(TMP_Dropdown dropdown, bool isPlaceholder)
    {
        if (dropdown.captionText == null) return;
        dropdown.captionText.color     = isPlaceholder ? ColorPlaceholder : ColorNormal;
        dropdown.captionText.alignment = TextAlignmentOptions.Center;
    }

    private void RefreshColor(TMP_Dropdown dropdown, string placeholder)
    {
        bool isPlaceholder = dropdown.options[dropdown.value].text == placeholder;
        SetCaptionColor(dropdown, isPlaceholder);
    }

    // Bangun string kondisi lengkap dari kategori + kondisi dropdown
    private string BuildKondisi()
    {
        string kategori = kategoriDropdown.options[kategoriDropdown.value].text;
        if (langkahAkhir.Contains(kategori)) return kategori;
        string kondisi = kondisiDropdown.options[kondisiDropdown.value].text;
        if (kondisi == PlaceholderKondisi) return "";
        return $"{kategori}: {kondisi}";
    }

    // ─── Generate steps per bahan ─────────────────────────────────────────────

    private List<string[]> GenerateStepsForIngredient(string bahan, int kondisi, bool isLast = false)
    {
        List<string[]> steps = new List<string[]>();
        string thenSiap = isLast ? "siapkan bahan dulu" : "lanjut ke bahan berikutnya";

        if (bahan == "daging")
        {
            switch (kondisi)
            {
                case 0:
                    steps.Add(new string[] { "if", "daging: belum ada",    "then", "ambil di lemari", "else", "panggang daging", bahan });
                    steps.Add(new string[] { "if", "daging: belum matang", "then", "panggang daging", "else", thenSiap,          bahan });
                    break;
                case 1:
                    steps.Add(new string[] { "if", "daging: belum matang", "then", "panggang daging", "else", thenSiap, bahan });
                    break;
                case 2:
                    steps.Add(new string[] { "if", "daging: sudah matang", "then", thenSiap, "else", "panggang daging", bahan });
                    break;
            }
        }
        else if (bahan == "roti")
        {
            switch (kondisi)
            {
                case 0:
                    steps.Add(new string[] { "if", "roti: belum ada", "then", "ambil di lemari", "else", thenSiap, bahan });
                    break;
                case 1:
                    steps.Add(new string[] { "if", "roti: sudah ada", "then", thenSiap, "else", "ambil di lemari", bahan });
                    break;
            }
        }
        else
        {
            string aksiPotong = "potong " + bahan;
            switch (kondisi)
            {
                case 0:
                    steps.Add(new string[] { "if", bahan + ": belum ada",      "then", "ambil di lemari", "else", aksiPotong, bahan });
                    steps.Add(new string[] { "if", bahan + ": belum dipotong", "then", aksiPotong,         "else", thenSiap,  bahan });
                    break;
                case 1:
                    steps.Add(new string[] { "if", bahan + ": belum dipotong", "then", aksiPotong, "else", thenSiap, bahan });
                    break;
                case 2:
                    steps.Add(new string[] { "if", bahan + ": sudah dipotong", "then", thenSiap, "else", aksiPotong, bahan });
                    break;
            }
        }

        return steps;
    }

    public void BuildStepList()
    {
        currentStepList.Clear();
        currentStep = 0;

        List<RecipeSO> waitingRecipes = DeliveryManager.Instance.GetWaitingRecipeSOList();
        if (waitingRecipes.Count <= 0) return;

        RecipeSO currentRecipe = waitingRecipes[0];

        var soToName = new Dictionary<string, string>()
        {
            { "cabbageslices",   "kol"   },
            { "tomatoslices",    "tomat" },
            { "meatpattycooked", "daging"},
            { "bread",           "roti"  },
            { "cheeseslices",    "keju"  },
        };

        var recipeIngredients = new List<string>();
        foreach (KitchenObjectSO ingredient in currentRecipe.kitchenObjectSOList)
        {
            string soName = ingredient.name.ToLower();
            if (!soToName.ContainsKey(soName)) { Debug.LogWarning("Ingredient belum terdaftar: " + soName); continue; }
            recipeIngredients.Add(soToName[soName]);
        }

        for (int i = 0; i < recipeIngredients.Count; i++)
        {
            string bahan   = recipeIngredients[i];
            bool   isLast  = (i == recipeIngredients.Count - 1);
            int    kondisi = Level3Initializer.Instance != null ? Level3Initializer.Instance.GetKondisi(bahan) : 0;
            foreach (string[] step in GenerateStepsForIngredient(bahan, kondisi, isLast))
                currentStepList.Add(step);
        }

        currentStepList.Add(new string[] { "if", "bahan: sudah siap",        "then", "ambil piring",           "else", "siapkan bahan dulu",          "-" });
        currentStepList.Add(new string[] { "if", "piring: sudah diambil",   "then", "simpan bahan di piring", "else", "ambil piring dulu",           "-" });
        currentStepList.Add(new string[] { "if", "bahan: lengkap di piring","then", "antar ke pelanggan",     "else", "simpan bahan di piring dulu", "-" });

        EnableInput();
        outputText.text = "Pasangan 1 dari " + currentStepList.Count + "\nCek kondisi dapur, lalu isi IF dan ELSE!";
    }

    public void LockForNextInput()
    {
        if (currentStepList.Count == 0 || currentStep >= currentStepList.Count) return;
        EnableInput();
        outputText.text = "Pasangan " + (currentStep + 1) + " dari " + currentStepList.Count + "\nCek kondisi dapur, lalu isi IF dan ELSE!";
    }

    // ─── Enable / Disable input ───────────────────────────────────────────────

    private void EnableInput()
    {
        ifInputField.text         = "if";
        ifInputField.interactable = false;

        // Kategori aktif, reset ke "-"
        kategoriDropdown.interactable = true;
        kategoriDropdown.value        = 0;

        // Kondisi & aksi dikunci sampai kategori dipilih
        kondisiDropdown.gameObject.SetActive(true);
        kondisiDropdown.interactable  = false;
        kondisiDropdown.value         = 0;

        thenInputField.text         = "then";
        thenInputField.interactable = false;

        ifAksiDropdown.interactable  = false;
        ifAksiDropdown.value         = 0;

        elseInputField.text         = "else";
        elseInputField.interactable = false;

        elseAksiDropdown.interactable = false;
        elseAksiDropdown.value        = 0;
    }

    private void DisableInput()
    {
        ifInputField.text         = "";
        ifInputField.interactable = false;
        kategoriDropdown.interactable = false;
        kategoriDropdown.value        = 0;
        kondisiDropdown.gameObject.SetActive(true);
        kondisiDropdown.value = 0;
        thenInputField.text         = "";
        thenInputField.interactable = false;
        ifAksiDropdown.interactable = false;
        ifAksiDropdown.value        = 0;
        elseInputField.text         = "";
        elseInputField.interactable = false;
        elseAksiDropdown.interactable = false;
        elseAksiDropdown.value        = 0;
    }

    // ─── Validasi ─────────────────────────────────────────────────────────────

    public void CheckCode()
    {
        if (currentStepList.Count == 0) { BuildStepList(); return; }

        string ifKondisi  = BuildKondisi();
        string ifAksi     = ifAksiDropdown.options[ifAksiDropdown.value].text;
        string elseAksi   = elseAksiDropdown.options[elseAksiDropdown.value].text;

        string expKondisi  = currentStepList[currentStep][1];
        string expIfAksi   = currentStepList[currentStep][3];
        string expElseAksi = currentStepList[currentStep][5];
        string expBahan    = currentStepList[currentStep][6];

        bool ifBenar   = ifKondisi == expKondisi && ifAksi == expIfAksi;
        bool elseBenar = elseAksi  == expElseAksi;

        if (ifBenar && elseBenar)
        {
            currentStep++;
            DisableInput();

            if (expBahan != "-") PlayerAutoAction.Instance.SetBahanSaatIni(expBahan);

            bool allDone      = currentStep >= currentStepList.Count;
            bool isSkipAction = expIfAksi == "lanjut ke bahan berikutnya" || expIfAksi == "siapkan bahan dulu";

            if (isSkipAction)
            {
                if (allDone) { FinishAll(); return; }
                string nextBahan = currentStepList[currentStep][6];
                outputText.text = "Benar! Bahan sudah siap — lanjut.\n" +
                    (nextBahan != "-" ? "Lanjut ke bahan: " + nextBahan : "Lanjut ke langkah berikutnya!");
                EnableInput();
            }
            else
            {
                PlayerAutoAction.Instance.ExecuteAction(expIfAksi);
                if (allDone) { FinishAll(); return; }
                string nextBahan = currentStepList[currentStep][6];
                outputText.text = "Jawaban benar! Player sedang melakukan aksi..." +
                    (nextBahan != "-" ? " Analisis kondisi bahan berikutnya!" : "");
            }
        }
        else
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlayWrongOrderSound();
            KitchenGameManager.Instance.LoseLife();
            string feedback = "Kurang tepat.";
            if (!ifBenar)
            {
                if (ifKondisi != expKondisi) feedback += " Kondisi IF salah, bahan apa yang dicek?";
                else if (ifAksi != expIfAksi) feedback += " Aksi IF salah, jika kondisi terpenuhi, apa yang dilakukan?";
            }
            if (!elseBenar) feedback += " Aksi ELSE salah, jika kondisi tidak terpenuhi, apa yang dilakukan?";
            feedback += "\n Nyawa: " + KitchenGameManager.Instance.GetLives() + "/5";
            outputText.text = feedback;
        }
    }

    private void FinishAll()
    {
        outputText.text = "Semua langkah selesai!\nMakanan siap diantar!";
        currentStep = 0;
        currentStepList.Clear();
    }
}
