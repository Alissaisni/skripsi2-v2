using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DeliveryManager : MonoBehaviour
{
    public event EventHandler OnRecipeSpawned;
    public event EventHandler OnRecipeCompleted;
    public event EventHandler OnRecipeSuccess;
    public event EventHandler OnRecipeFailed;

    public static DeliveryManager Instance { get; private set; }

    [SerializeField] private RecipeListSO recipeListSO;

    private List<RecipeSO> waitingRecipeSOList;
    private float spawnRecipeTimer;
    private float spawnRecipeTimerMax = 2f;
    private int successfulRecipesAmount;
    private int recipeIndex = 0;

    private void Awake()
    {
        Instance = this;
        waitingRecipeSOList = new List<RecipeSO>();
    }

    private void Update()
    {
        if (KitchenGameManager.Instance.IsGamePlaying() && waitingRecipeSOList.Count == 0)
        {
            spawnRecipeTimer -= Time.deltaTime;
            if (spawnRecipeTimer <= 0f)
            {
                spawnRecipeTimer = spawnRecipeTimerMax;

                RecipeSO waitingRecipeSO = recipeListSO.recipeSOList[recipeIndex % recipeListSO.recipeSOList.Count];
                recipeIndex++;

                waitingRecipeSOList.Add(waitingRecipeSO);

                // Reset kondisi + spawn bahan DULU sebelum event,
                // supaya subscriber (RandomOrderManager) bisa melihat kondisi yang benar.
                if (Level3Initializer.Instance != null)
                    Level3Initializer.Instance.ResetForNewRecipe();

                if (RandomSceneInitializer.Instance != null)
                    RandomSceneInitializer.Instance.ResetForNewRecipe();

                // Panggil checker sesuai level yang aktif
                if (PseudoCodeChecker.Instance != null)
                    PseudoCodeChecker.Instance.BuildStepList();

                if (PseudoCodeCheckerLevel3.Instance != null)
                    PseudoCodeCheckerLevel3.Instance.BuildStepList();

                // Event difire setelah state siap
                OnRecipeSpawned?.Invoke(this, EventArgs.Empty);

                // Lock player
                Player.Instance.canMove = false;
            }
        }
    }

    public void DeliveryRecipe(PlateKitchenObject plateKitchenObject)
    {
        for (int i = 0; i < waitingRecipeSOList.Count; i++)
        {
            RecipeSO waitingRecipeSO = waitingRecipeSOList[i];

            if (waitingRecipeSO.kitchenObjectSOList.Count == plateKitchenObject.GetKitchenObjectSOList().Count)
            {
                bool plateContentsMatchesRecipe = true;

                foreach (KitchenObjectSO recipeKitchenObjectSO in waitingRecipeSO.kitchenObjectSOList)
                {
                    bool ingredientFound = false;

                    foreach (KitchenObjectSO plateKitchenObjectSO in plateKitchenObject.GetKitchenObjectSOList())
                    {
                        if (plateKitchenObjectSO == recipeKitchenObjectSO)
                        {
                            ingredientFound = true;
                            break;
                        }
                    }

                    if (!ingredientFound)
                    {
                        plateContentsMatchesRecipe = false;
                    }
                }

                if (plateContentsMatchesRecipe)
                {
                    successfulRecipesAmount++;
                    waitingRecipeSOList.RemoveAt(i);
                    OnRecipeCompleted?.Invoke(this, EventArgs.Empty);
                    OnRecipeSuccess?.Invoke(this, EventArgs.Empty);

                    // ✅ Lock player lagi untuk recipe berikutnya
                    Player.Instance.canMove = false;

                    return;
                }
            }
        }

        OnRecipeFailed?.Invoke(this, EventArgs.Empty);
    }

    public List<RecipeSO> GetWaitingRecipeSOList()
    {
        return waitingRecipeSOList;
    }

    public int GetSuccessfulRecipesAmount()
    {
        return successfulRecipesAmount;
    }
}