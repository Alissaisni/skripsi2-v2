using TMPro;
using UnityEngine;

public class RandomInstruksiUI : MonoBehaviour
{
    [SerializeField] private GameObject instruksiPanel;   // GameObject "Instruksi" (parent)
    [SerializeField] private TMP_Text   instruksiText;    // TMP_Text child "Instruksi"

    public static RandomInstruksiUI Instance { get; private set; }
    public static bool IsBlocking { get; private set; } = false;
    private bool waitingForC = false;

    private void Awake() => Instance = this;

    private void Start()
    {
        instruksiPanel.SetActive(false);
        DeliveryManager.Instance.OnRecipeSpawned += OnRecipeSpawned;
    }

    private void OnDestroy()
    {
        if (DeliveryManager.Instance != null)
            DeliveryManager.Instance.OnRecipeSpawned -= OnRecipeSpawned;
    }

    private void OnRecipeSpawned(object sender, System.EventArgs e)
    {
        TampilkanInstruksi();
    }

    private void TampilkanInstruksi()
    {
        ShowMessage(
            "Resep telah muncul! Amati kondisi bahan di dapur. Screenshot layar untuk LKPD!\n" +
            "Tekan C untuk mulai memasak");
    }

    public void ShowMessage(string pesan)
    {
        instruksiText.text = pesan;
        instruksiPanel.SetActive(true);
        waitingForC = true;
        IsBlocking  = true;
    }

    private void Update()
    {
        if (!waitingForC) return;

        // Paksa freeze setiap frame selama panel tampil,
        // karena GameSceneController terus set canMove = true tiap frame.
        Player.Instance.canMove = false;

        if (Input.GetKeyDown(KeyCode.C))
        {
            instruksiPanel.SetActive(false);
            waitingForC = false;
            IsBlocking = false;
        }
    }

}
