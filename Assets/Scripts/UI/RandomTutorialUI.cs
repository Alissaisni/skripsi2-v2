using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class RandomTutorialUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject tutorialPanel;

    [Header("Images")]
    [SerializeField] private GameObject introImage;   // Image khusus foto 1, atur ukuran di Inspector
    [SerializeField] private Image stepsImage;        // Image khusus foto 2-4, SetNativeSize otomatis

    [Header("Foto Step (assign 3 sprite: step 1, 2, 3)")]
    [SerializeField] private Sprite[] stepSprites;

    [Header("Tombol Navigasi")]
    [SerializeField] private Button nextButton;
    [SerializeField] private Button mulaiButton;
    [SerializeField] private Button prevButton;

    [Header("SFX Tombol")]
    [SerializeField] private AudioClip buttonSFX;

    private int currentPage = 0;
    private int totalPages;
    private bool isShowing = false;
    private AudioSource sfxSource;

    private void Awake()
    {
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.spatialBlend = 0f;
        sfxSource.playOnAwake = false;
        sfxSource.clip = buttonSFX;
    }

    private void Start()
    {
        totalPages = 1 + stepSprites.Length; // 1 intro + jumlah step

        nextButton.onClick.AddListener(OnNext);
        mulaiButton.onClick.AddListener(MulaiGame);
        prevButton.onClick.AddListener(OnPrev);

        tutorialPanel.SetActive(true);
        isShowing = true;

        if (MusicManager.Instance != null) MusicManager.Instance.StopMusic();

        StartCoroutine(InitFirstPage());
    }

    private void Update()
    {
        if (isShowing && Player.Instance != null)
            Player.Instance.canMove = false;
    }

    private IEnumerator InitFirstPage()
    {
        yield return null;
        ShowPage(0);
    }

    private void PlayButtonSFX()
    {
        if (sfxSource != null && sfxSource.clip != null)
            sfxSource.Play();
    }

    private void OnNext()
    {
        PlayButtonSFX();
        if (currentPage < totalPages - 1)
            ShowPage(currentPage + 1);
    }

    private void OnPrev()
    {
        PlayButtonSFX();
        if (currentPage > 0)
            ShowPage(currentPage - 1);
    }

    private void ShowPage(int index)
    {
        currentPage = index;

        bool isIntro = index == 0;
        introImage.SetActive(isIntro);
        stepsImage.gameObject.SetActive(!isIntro);

        if (!isIntro)
        {
            int stepIndex = index - 1;
            if (stepIndex < stepSprites.Length)
            {
                stepsImage.sprite = stepSprites[stepIndex];
                stepsImage.SetNativeSize();
            }
        }

        bool isLastPage = index == totalPages - 1;
        prevButton.gameObject.SetActive(index > 0);
        nextButton.gameObject.SetActive(!isLastPage);
        mulaiButton.gameObject.SetActive(isLastPage);
    }

    private void MulaiGame()
    {
        PlayButtonSFX();
        isShowing = false;
        tutorialPanel.SetActive(false);
        if (Player.Instance != null) Player.Instance.canMove = true;
        if (MusicManager.Instance != null) MusicManager.Instance.PlayMusic();
        KitchenGameManager.Instance.StartCountdown();
    }
}
