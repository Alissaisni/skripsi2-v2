using UnityEngine;
using UnityEngine.UI;

public class GuidebookUI : MonoBehaviour
{
    public static GuidebookUI Instance { get; private set; }

    [SerializeField] private Button exitButton;
    [SerializeField] private Button guidebookButton;

    private void Awake() => Instance = this;

    private void Start()
    {
        exitButton.onClick.AddListener(Hide);
        if (guidebookButton != null)
            guidebookButton.onClick.AddListener(Show);

        gameObject.SetActive(false);
    }

    public void Show() => gameObject.SetActive(true);
    public void Hide() => gameObject.SetActive(false);
}
