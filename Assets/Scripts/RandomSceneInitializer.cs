using System.Collections.Generic;
using UnityEngine;

public class RandomSceneInitializer : MonoBehaviour
{
    public static RandomSceneInitializer Instance { get; private set; }

    [SerializeField] private ClearCounter[]   clearCounters;
    [SerializeField] private StoveCounter[]   stoveCounters;
    [SerializeField] private CuttingCounter[] cuttingCounters;

    [SerializeField] private KitchenObjectSO meatPattyCooked;
    [SerializeField] private KitchenObjectSO meatPattyUncooked;
    [SerializeField] private KitchenObjectSO cabbageSlices;
    [SerializeField] private KitchenObjectSO cabbageWhole;
    [SerializeField] private KitchenObjectSO tomatoSlices;
    [SerializeField] private KitchenObjectSO tomatoWhole;
    [SerializeField] private KitchenObjectSO cheeseSlices;
    [SerializeField] private KitchenObjectSO cheeseWhole;
    [SerializeField] private KitchenObjectSO breadSO;

    public int dagingKondisi { get; private set; }
    public int tomatKondisi  { get; private set; }
    public int kolKondisi    { get; private set; }
    public int kejuKondisi   { get; private set; }
    public int rotiKondisi   { get; private set; }

    private int counterIndex;

    private void Awake() => Instance = this;

    private void Start()
    {
        dagingKondisi = 0;
        tomatKondisi  = 0;
        kolKondisi    = 0;
        kejuKondisi   = 0;
        rotiKondisi   = 0;
    }

    private HashSet<string> GetRecipeIngredientNames(RecipeSO recipe)
    {
        var result = new HashSet<string>();
        var soToName = new Dictionary<string, string>
        {
            { "cabbageslices",   "kol"   },
            { "tomatoslices",    "tomat" },
            { "meatpattycooked", "daging"},
            { "bread",           "roti"  },
            { "cheeseslices",    "keju"  },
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

        Debug.Log($"[RandomSceneInitializer] daging={dagingKondisi}, tomat={tomatKondisi}, " +
                  $"kol={kolKondisi}, keju={kejuKondisi}, roti={rotiKondisi}");
    }

    private void SpawnBahan(int kondisi, KitchenObjectSO raw, KitchenObjectSO processed)
    {
        if (kondisi == 0 || counterIndex >= clearCounters.Length) return;
        KitchenObjectSO toSpawn = kondisi == 1 ? raw : processed;
        KitchenObject.SpawnKitchenObject(toSpawn, clearCounters[counterIndex++]);
    }

    public void ResetForNewRecipe()
    {
        foreach (ClearCounter counter in clearCounters)
            if (counter.HasKitchenObject())
                counter.GetKitchenObject().DestroySelf();

        var waitingRecipes    = DeliveryManager.Instance?.GetWaitingRecipeSOList();
        var recipeIngredients = (waitingRecipes != null && waitingRecipes.Count > 0)
            ? GetRecipeIngredientNames(waitingRecipes[0])
            : new HashSet<string>();

        dagingKondisi = recipeIngredients.Contains("daging") ? Random.Range(0, 3) : 0;
        tomatKondisi  = recipeIngredients.Contains("tomat")  ? Random.Range(0, 3) : 0;
        kolKondisi    = recipeIngredients.Contains("kol")    ? Random.Range(0, 3) : 0;
        kejuKondisi   = recipeIngredients.Contains("keju")   ? Random.Range(0, 3) : 0;
        rotiKondisi   = recipeIngredients.Contains("roti")   ? Random.Range(0, 2) : 0;

        SpawnIngredients();
        Debug.Log("[RandomSceneInitializer] Reset + spawn random kondisi untuk resep baru.");
    }

    public ClearCounter[] GetClearCounters() => clearCounters;

    public int GetKondisi(string bahan) => bahan switch
    {
        "daging" => dagingKondisi,
        "tomat"  => tomatKondisi,
        "kol"    => kolKondisi,
        "keju"   => kejuKondisi,
        "roti"   => rotiKondisi,
        _        => 0
    };
}
