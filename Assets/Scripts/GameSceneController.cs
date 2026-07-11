using System;
using UnityEngine;

/// <summary>
/// Khusus untuk GameScene — gameplay WASD/E/F tanpa pseudocode.
/// Tambahkan komponen ini ke GameObject mana saja di GameScene.
/// </summary>
public class GameSceneController : MonoBehaviour
{
    private void Update()
    {
        if (KitchenGameManager.Instance == null || Player.Instance == null) return;

        if (KitchenGameManager.Instance.IsGamePlaying() && !RandomInstruksiUI.IsBlocking)
            Player.Instance.canMove = true;
    }
}
