using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ✅ Enum di LUAR class supaya bisa diakses DropZone, Level4Manager, dll
public enum BlockType { IF, ELSE, AKSI, OTHER }

public class DraggableItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Tipe Blok")]
    public BlockType blockType = BlockType.OTHER;

    [Header("Label yang tampil di Area Susun saat di-drop")]
    public string blockLabel = "";

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private GameObject ghost;
    private RectTransform ghostRect;

    [HideInInspector] public bool droppedSuccessfully = false;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        droppedSuccessfully = false;

        // Spawn ghost (clone) yang di-drag, asli tetap di tempat
        ghost = Instantiate(gameObject, transform.root);
        ghostRect = ghost.GetComponent<RectTransform>();

        ghostRect.position = rectTransform.position;
        ghostRect.sizeDelta = rectTransform.sizeDelta;

        CanvasGroup ghostCG = ghost.GetComponent<CanvasGroup>();
        if (ghostCG == null) ghostCG = ghost.AddComponent<CanvasGroup>();
        ghostCG.alpha = 0.6f;
        ghostCG.blocksRaycasts = false;

        // Hapus DraggableItem dari ghost supaya tidak nested drag
        Destroy(ghost.GetComponent<DraggableItem>());
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (ghost != null)
            ghostRect.anchoredPosition += eventData.delta / transform.root.localScale.x;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (ghost != null)
        {
            Destroy(ghost);
            ghost = null;
        }
    }
}