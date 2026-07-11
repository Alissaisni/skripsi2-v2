using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{

    [SerializeField] private Button playButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Loader.Scene levelToLoad = Loader.Scene.Level2;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip clickSound;

    private void Awake()
    {
        playButton.onClick.AddListener(() =>   //Lambda
        {
            audioSource.PlayOneShot(clickSound);
            Loader.Load(levelToLoad);
        });

        quitButton.onClick.AddListener(() =>   //Lambda
        {
            Application.Quit();
        });

        settingsButton.onClick.AddListener(() =>
        {
            audioSource.PlayOneShot(clickSound);
            OptionsUI.Instance.ShowFromButton();
        });

        Time.timeScale = 1f;
    }

}
