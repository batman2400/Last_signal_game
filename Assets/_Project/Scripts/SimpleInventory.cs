using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SimpleInventory : MonoBehaviour
{
    [SerializeField] private TMP_Text inventoryText;
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private Transform itemListContainer;
    [SerializeField] private PlayerVitals vitals;
    [SerializeField] private MapUI mapUi;
    [SerializeField] private ReadableItemUI bookUi;

    private readonly Dictionary<string, int> _items = new Dictionary<string, int>();

    public event Action OnInventoryChanged;

    public bool IsOpen => inventoryPanel != null && inventoryPanel.activeSelf;

    private void Start()
    {
        if (inventoryPanel != null)
            inventoryPanel.SetActive(false);
        RefreshUI();
    }

    private void Update()
    {
        if (inventoryPanel == null || Time.timeScale <= 0f)
            return;

        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.tabKey.wasPressedThisFrame)
        {
            if (IsOpen)
                ClosePanel();
            else if (!Act1FlowManager.BlocksGameplay && !Act1FlowManager.IsReading && !Act1FlowManager.MapIsOpen)
                OpenPanel();
        }
    }

    public void OpenPanel()
    {
        if (inventoryPanel == null)
            return;

        inventoryPanel.SetActive(true);
        RebuildRows();
        if (Act1FlowManager.Instance != null)
            Act1FlowManager.Instance.SetLookEnabled(false);
    }

    public void ClosePanel()
    {
        if (inventoryPanel == null)
            return;

        inventoryPanel.SetActive(false);
        if (Act1FlowManager.Instance != null)
            Act1FlowManager.Instance.SetLookEnabled(true);
    }

    public void AddItem(string itemName, int amount = 1)
    {
        if (string.IsNullOrEmpty(itemName) || amount <= 0)
            return;

        if (_items.TryGetValue(itemName, out int existing))
            _items[itemName] = existing + amount;
        else
            _items[itemName] = amount;

        if (itemName == "Radio Battery")
            GameStateManager.Instance?.MarkRadioBatteryFound();

        RefreshUI();
        OnInventoryChanged?.Invoke();
    }

    public bool RemoveItem(string itemName, int amount = 1)
    {
        if (string.IsNullOrEmpty(itemName) || amount <= 0)
            return false;

        int current = GetCount(itemName);
        if (current < amount)
            return false;

        int remaining = current - amount;
        if (remaining <= 0)
            _items.Remove(itemName);
        else
            _items[itemName] = remaining;

        RefreshUI();
        OnInventoryChanged?.Invoke();
        return true;
    }

    public int GetCount(string itemName)
    {
        if (string.IsNullOrEmpty(itemName))
            return 0;

        return _items.TryGetValue(itemName, out int count) ? count : 0;
    }

    public int GetItemCount(string itemName)
    {
        return GetCount(itemName);
    }

    private void RefreshUI()
    {
        if (inventoryText == null)
            return;

        var sb = new StringBuilder();
        sb.AppendLine("Inventory:");

        if (_items.Count == 0)
        {
            sb.Append("(Empty)");
        }
        else
        {
            foreach (var kvp in _items)
            {
                sb.AppendLine($"{kvp.Key}: {kvp.Value}");
            }
        }

        inventoryText.text = sb.ToString().TrimEnd();
        if (IsOpen)
            RebuildRows();
    }

    private void RebuildRows()
    {
        if (itemListContainer == null)
            return;

        for (int i = itemListContainer.childCount - 1; i >= 0; i--)
            Destroy(itemListContainer.GetChild(i).gameObject);

        if (_items.Count == 0)
        {
            CreateLabelRow("(Inventory is empty)");
            return;
        }

        foreach (var kvp in _items)
            CreateItemRow(kvp.Key, kvp.Value);
    }

    private void CreateLabelRow(string message)
    {
        var row = new GameObject("EmptyLabel", typeof(RectTransform));
        row.transform.SetParent(itemListContainer, false);
        var layout = row.AddComponent<LayoutElement>();
        layout.preferredHeight = 40f;
        var tmp = row.AddComponent<TextMeshProUGUI>();
        tmp.text = message;
        tmp.fontSize = 22f;
        tmp.color = new Color(0.8f, 0.8f, 0.8f);
        tmp.alignment = TextAlignmentOptions.Center;
        if (inventoryText != null && inventoryText.font != null)
            tmp.font = inventoryText.font;
    }

    private void CreateItemRow(string itemName, int count)
    {
        var row = new GameObject("Row_" + itemName, typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(itemListContainer, false);
        row.GetComponent<Image>().color = new Color(0.14f, 0.16f, 0.14f, 0.9f);
        var layout = row.AddComponent<LayoutElement>();
        layout.preferredHeight = 44f;

        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(12, 12, 6, 6);
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(row.transform, false);
        var labelElem = labelGo.AddComponent<LayoutElement>();
        labelElem.flexibleWidth = 1f;
        var tmp = labelGo.AddComponent<TextMeshProUGUI>();
        tmp.text = $"{itemName} x{count}";
        tmp.fontSize = 22f;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        if (inventoryText != null && inventoryText.font != null)
            tmp.font = inventoryText.font;

        if (CanUse(itemName))
            CreateRowButton(row.transform, "Use", new Color(0.2f, 0.55f, 0.25f, 1f), () => HandleUse(itemName));

        CreateRowButton(row.transform, "Remove", new Color(0.6f, 0.2f, 0.2f, 1f), () => RemoveItem(itemName, 1));
    }

    private void CreateRowButton(Transform parent, string label, Color bgColor, UnityEngine.Events.UnityAction onClick)
    {
        var btnGo = new GameObject(label + "Btn", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(parent, false);
        btnGo.GetComponent<Image>().color = bgColor;
        var elem = btnGo.AddComponent<LayoutElement>();
        elem.preferredWidth = 96f;

        var btn = btnGo.GetComponent<Button>();
        btn.onClick.AddListener(onClick);

        var textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(btnGo.transform, false);
        var rt = textGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 20f;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        if (inventoryText != null && inventoryText.font != null)
            tmp.font = inventoryText.font;
    }

    private static bool CanUse(string itemName)
    {
        return itemName == "Bandages"
            || itemName == "Painkillers"
            || itemName == "Water Bottle"
            || itemName == "Chocolates"
            || itemName == "Canned Rations"
            || itemName == "Map"
            || itemName == "Instruction Book";
    }

    private void HandleUse(string itemName)
    {
        if (vitals != null && vitals.TryUseItem(itemName))
            return;

        if (itemName == "Map" && mapUi != null)
        {
            ClosePanel();
            mapUi.Open();
            return;
        }

        if (itemName == "Instruction Book" && bookUi != null)
        {
            ClosePanel();
            bookUi.Open();
        }
    }
}
