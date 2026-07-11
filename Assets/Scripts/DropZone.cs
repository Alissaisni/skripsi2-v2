using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public class PlacedBlock
{
    public BlockType blockType;
    public int indentLevel;
    public string blockLabel;
}

public class DropZone : MonoBehaviour, IDropHandler
{
    [Header("Row Prefabs - Assign di Inspector")]
    public GameObject ifRowPrefab;
    public GameObject elseRowPrefab;
    public GameObject aksiRowPrefab;

    [Header("Indent per level nested (px)")]
    public float indentSize = 30f;

    private int currentIndentLevel = 0;
    private List<BlockType> placedTypes   = new List<BlockType>();
    private List<int>       placedIndents = new List<int>();
    private List<GameObject> spawnedRows  = new List<GameObject>();

    private void Start()
    {
        VerticalLayoutGroup vlg = GetComponent<VerticalLayoutGroup>();
        if (vlg == null) vlg = gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 4f;
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.padding = new RectOffset(8, 8, 8, 8);
    }

    public void OnDrop(PointerEventData eventData)
    {
        GameObject draggedObj = eventData.pointerDrag;
        if (draggedObj == null) return;

        DraggableItem draggableItem = draggedObj.GetComponent<DraggableItem>();
        if (draggableItem == null) return;

        draggableItem.droppedSuccessfully = true;
        SpawnRow(draggableItem.blockType);
    }

    private void SpawnRow(BlockType blockType)
    {
        GameObject prefabToSpawn = null;
        switch (blockType)
        {
            case BlockType.IF:   prefabToSpawn = ifRowPrefab;   break;
            case BlockType.ELSE: prefabToSpawn = elseRowPrefab; break;
            case BlockType.AKSI: prefabToSpawn = aksiRowPrefab; break;
            default: return;
        }

        if (prefabToSpawn == null)
        {
            Debug.LogWarning("Prefab untuk " + blockType + " belum di-assign!");
            return;
        }

        // ELSE mundur dulu sebelum spawn
        if (blockType == BlockType.ELSE)
            currentIndentLevel = Mathf.Max(0, currentIndentLevel - 1);

        GameObject row = Instantiate(prefabToSpawn, this.transform);
        RectTransform rowRect = row.GetComponent<RectTransform>();

        // Make InputField stretch to fill available row width
        HorizontalLayoutGroup hlg = row.GetComponent<HorizontalLayoutGroup>();
        if (hlg != null)
        {
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = false;
        }

        bool hasInputField = row.GetComponentInChildren<TMP_InputField>() != null;
        foreach (Transform child in row.transform)
        {
            LayoutElement le = child.GetComponent<LayoutElement>()
                            ?? child.gameObject.AddComponent<LayoutElement>();
            if (child.GetComponent<TMP_InputField>() != null || !hasInputField)
                le.flexibleWidth = 1f;
            else
            {
                le.flexibleWidth = 0f;
                float labelW = child.GetComponent<RectTransform>().sizeDelta.x;
                le.minWidth = labelW > 0 ? labelW : 50f;
            }
        }

        // Terapkan indent
        float indentOffset = currentIndentLevel * indentSize;
        rowRect.offsetMin = new Vector2(indentOffset, rowRect.offsetMin.y);

        // Simpan tipe dan indent (label diambil nanti saat RUN)
        placedTypes.Add(blockType);
        placedIndents.Add(currentIndentLevel);
        spawnedRows.Add(row);

        // Wire up tombol X (delete)
        Button deleteBtn = row.transform.Find("Button")?.GetComponent<Button>();
        if (deleteBtn != null)
            deleteBtn.onClick.AddListener(() => RemoveRow(row));

        // IF naikkan indent untuk baris berikutnya
        if (blockType == BlockType.IF)
            currentIndentLevel++;
    }

    private void RemoveRow(GameObject row)
    {
        int index = spawnedRows.IndexOf(row);
        if (index < 0) return;
        spawnedRows.RemoveAt(index);
        placedTypes.RemoveAt(index);
        placedIndents.RemoveAt(index);
        Destroy(row);
    }

    // ✅ Dipanggil Level4Manager saat RUN
    // Baca teks InputField dari tiap row saat itu juga
    public List<PlacedBlock> GetPlacedBlocks()
    {
        List<PlacedBlock> result = new List<PlacedBlock>();

        for (int i = 0; i < spawnedRows.Count; i++)
        {
            // Ambil teks dari InputField di dalam row
            string label = "";
            TMP_InputField inputField = spawnedRows[i].GetComponentInChildren<TMP_InputField>();
            if (inputField != null)
                label = inputField.text.Trim();

            result.Add(new PlacedBlock
            {
                blockType   = placedTypes[i],
                indentLevel = placedIndents[i],
                blockLabel  = label
            });
        }

        return result;
    }

    // Dipanggil tombol CLEAR
    public void ClearAll()
    {
        foreach (Transform child in transform)
            Destroy(child.gameObject);

        placedTypes.Clear();
        placedIndents.Clear();
        spawnedRows.Clear();
        currentIndentLevel = 0;
    }
}