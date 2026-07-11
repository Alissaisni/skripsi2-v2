using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ClearCounter : BaseCounter
{
    [SerializeField] private KitchenObjectSO kitchenObjectSO;

    public override void Interact(Player player)
    {
        if (!HasKitchenObject())
        {
            if (player.HasKitchenObject())
            {
                // ✅ Cek apakah langkah saat ini memang simpan di counter
                // Validasi Level 2 hanya aktif jika Level 3 checker tidak ada
                if (PseudoCodeChecker.Instance != null && PseudoCodeCheckerLevel3.Instance == null)
                {
                    string lastStep = PseudoCodeChecker.Instance.GetLastCompletedStep();
                    if (lastStep != "" && !lastStep.Contains("simpan di counter"))
                    {
                        // Aksi tidak sesuai — tampilkan feedback, tanpa kurangi nyawa
                        PseudoCodeChecker.Instance.ShowWrongActionFeedback();
                        return;
                    }
                }

                player.GetKitchenObject().SetKitchenObjectParent(this);
                player.canMove = false;
                PseudoCodeChecker.Instance?.LockForNextInput();
            }
        }
        else
        {
            if (player.HasKitchenObject())
            {
                if (player.GetKitchenObject().TryGetPlate(out PlateKitchenObject plateKitchenObject))
                {
                    if (plateKitchenObject.TryAddIngredient(GetKitchenObject().GetKitchenObjectSO()))
                    {
                        GetKitchenObject().DestroySelf();
                    }
                }
                else
                {
                    if (GetKitchenObject().TryGetPlate(out plateKitchenObject))
                    {
                        if (plateKitchenObject.TryAddIngredient(player.GetKitchenObject().GetKitchenObjectSO()))
                        {
                            player.GetKitchenObject().DestroySelf();
                        }
                    }
                }
            }
            else
            {
                GetKitchenObject().SetKitchenObjectParent(player);
            }
        }
    }
}