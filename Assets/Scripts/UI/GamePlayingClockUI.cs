using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GamePlayingClockUI : MonoBehaviour
{
    [SerializeField] private Image[] heartImages; // assign Heart1-5 di Inspector

    [SerializeField] private Sprite activeHeart;   // assign sprite "nyawa hid" di Inspector
    [SerializeField] private Sprite inactiveHeart; // assign sprite "nyawa mati" di Inspector

    private void Start()
    {
        KitchenGameManager.Instance.OnLivesChanged += OnLivesChanged;
        UpdateHearts();
    }

    private void OnLivesChanged(object sender, System.EventArgs e)
    {
        UpdateHearts();
    }

    private void UpdateHearts()
    {
        int lives = KitchenGameManager.Instance.GetLives();
        for (int i = 0; i < heartImages.Length; i++)
        {
            heartImages[i].sprite = i < lives ? activeHeart : inactiveHeart;
        }
    }
}