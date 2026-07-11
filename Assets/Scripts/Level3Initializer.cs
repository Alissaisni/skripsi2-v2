using System.Collections.Generic;
using UnityEngine;

public class Level3Initializer : MonoBehaviour
{
    public static Level3Initializer Instance { get; private set; }

    [SerializeField] private ClearCounter[] clearCounters;
    [SerializeField] private StoveCounter[] stoveCounters;
    [SerializeField] private CuttingCounter[] cuttingCounters;

    [SerializeField] private KitchenObjectSO meatPattyCooked;
    [SerializeField] private KitchenObjectSO meatPattyUncooked;
    [SerializeField] private KitchenObjectSO cabbageSlices;
    [SerializeField] private KitchenObjectSO cabbageWhole;
    [SerializeField] private KitchenObjectSO tomatoSlices;
    [SerializeField] private KitchenObjectSO tomatoWhole;
    [SerializeField] private KitchenObjectSO cheeseSlices;
    [SerializeField] private KitchenObjectSO cheeseWhole;
    [SerializeField] private KitchenObjectSO breadSO; // ✅ tambah ini

    public int dagingKondisi { get; private set; }
    public int tomatKondisi  { get; private set; }
    public int kolKondisi    { get; private set; }
    public int kejuKondisi   { get; private set; }
    public int rotiKondisi   { get; private set; }

    private int counterIndex = 0;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        // Kondisi awal semua 0, menunggu resep pertama muncul
        dagingKondisi = 0;
        tomatKondisi  = 0;
        kolKondisi    = 0;
        kejuKondisi   = 0;
        rotiKondisi   = 0;
    }

    private System.Collections.Generic.HashSet<string> GetRecipeIngredientNames(RecipeSO recipe)
    {
        var result = new System.Collections.Generic.HashSet<string>();
        System.Collections.Generic.Dictionary<string, string> soToName =
            new System.Collections.Generic.Dictionary<string, string>()
        {
            { "cabbageslices",   "kol" },
            { "tomatoslices",    "tomat" },
            { "meatpattycooked", "daging" },
            { "bread",           "roti" },
            { "cheeseslices",    "keju" },
        };
        foreach (KitchenObjectSO ingredient in recipe.kitchenObjectSOList)
        {
            string soName = ingredient.name.ToLower();
            if (soToName.ContainsKey(soName))
                result.Add(soToName[soName]);
        }
        return result;
    }

    private void SpawnIngredients()
    {
        counterIndex = 0;

        SpawnBahan(dagingKondisi, meatPattyUncooked, meatPattyCooked);
        SpawnBahan(tomatKondisi,  tomatoWhole,       tomatoSlices);
        SpawnBahan(kolKondisi,    cabbageWhole,      cabbageSlices);
        SpawnBahan(kejuKondisi,   cheeseWhole,       cheeseSlices);

        if (rotiKondisi == 1 && counterIndex < clearCounters.Length)
            KitchenObject.SpawnKitchenObject(breadSO, clearCounters[counterIndex++]);

        Debug.Log($"Kondisi spawn: daging={dagingKondisi}, tomat={tomatKondisi}, kol={kolKondisi}, keju={kejuKondisi}, roti={rotiKondisi}");
    }

    private void SpawnBahan(int kondisi, KitchenObjectSO raw, KitchenObjectSO processed)
    {
        if (kondisi == 0) return;

        if (kondisi == 1 && counterIndex < clearCounters.Length)
            KitchenObject.SpawnKitchenObject(raw, clearCounters[counterIndex++]);
        else if (kondisi == 2 && counterIndex < clearCounters.Length)
            KitchenObject.SpawnKitchenObject(processed, clearCounters[counterIndex++]);
    }

    public ClearCounter[] GetClearCounters() => clearCounters;

    public void ResetForNewRecipe()
    {
        // Bersihkan sisa bahan di clear counter dari resep sebelumnya
        foreach (ClearCounter counter in clearCounters)
        {
            if (counter.HasKitchenObject())
                counter.GetKitchenObject().DestroySelf();
        }

        // Tentukan bahan yang ada di resep sekarang
        var waitingRecipes = DeliveryManager.Instance?.GetWaitingRecipeSOList();
        var recipeIngredients = (waitingRecipes != null && waitingRecipes.Count > 0)
            ? GetRecipeIngredientNames(waitingRecipes[0])
            : new System.Collections.Generic.HashSet<string>();

        // Random kondisi hanya untuk bahan yang ada di resep
        // daging/kol/tomat/keju: 0=belum ada, 1=raw di counter, 2=sudah diproses
        // roti: 0=belum ada, 1=sudah ada (tidak perlu diproses)
        dagingKondisi = recipeIngredients.Contains("daging") ? Random.Range(0, 3) : 0;
        tomatKondisi  = recipeIngredients.Contains("tomat")  ? Random.Range(0, 3) : 0;
        kolKondisi    = recipeIngredients.Contains("kol")    ? Random.Range(0, 3) : 0;
        kejuKondisi   = recipeIngredients.Contains("keju")   ? Random.Range(0, 3) : 0;
        rotiKondisi   = recipeIngredients.Contains("roti")   ? Random.Range(0, 2) : 0;

        SpawnIngredients();
        Debug.Log("[Level3Initializer] Reset + spawn random kondisi untuk resep baru.");
    }

    public int GetKondisi(string bahan)
    {
        switch (bahan)
        {
            case "daging": return dagingKondisi;
            case "tomat":  return tomatKondisi;
            case "kol":    return kolKondisi;
            case "keju":   return kejuKondisi;
            case "roti":   return rotiKondisi;
            default:       return 0;
        }
    }
}