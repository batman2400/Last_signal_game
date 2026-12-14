using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SimpleInventory : MonoBehaviour
{
    [SerializeField] private TMP_Text inventoryText;
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private Transform itemListContainer;
    [SerializeField] private PlayerVitals vitals;
    [SerializeField] private CompassHUD compass;
    [SerializeField] private MapUI mapUi;
    [SerializeField] private ReadableItemUI bookUi;
    [SerializeField] private WeaponCombatController weaponCombat;

    private readonly Dictionary<string, int> _items = new Dictionary<string, int>();
    private readonly List<string> _orderedKeys = new List<string>();
    private string _selectedItemName;
    private string _statusHint;

    public event Action OnInventoryChanged;

    public bool IsOpen => inventoryPanel != null && inventoryPanel.activeSelf;

    private void Awake()
    {
        if (vitals == null)
            vitals = GetComponent<PlayerVitals>();
        if (weaponCombat == null)
            weaponCombat = GetComponentInParent<WeaponCombatController>();
        if (mapUi == null)
            mapUi = FindAnyObjectByType<MapUI>(FindObjectsInactive.Include);
        if (bookUi == null)
            bookUi = FindAnyObjectByType<ReadableItemUI>(FindObjectsInactive.Include);
        if (compass == null)
            compass = FindAnyObjectByType<CompassHUD>(FindObjectsInactive.Include);
        UIInputState.RegisterInputs(GetComponentInParent<StarterAssetsInputs>() ?? GetComponentInChildren<StarterAssetsInputs>(true));
    }

    private void Start()
    {
        UIInputState.EnsureEventSystem();
        if (inventoryPanel != null)
        {
            UIInputState.EnsureGraphicRaycaster(inventoryPanel.transform);
            EnsureInteractableCanvasGroup(inventoryPanel);
            inventoryPanel.SetActive(false);
        }
        RefreshUI();
    }

    private void OnDisable()
    {
        UIInputState.Pop(this);
    }

    private void Update()
    {
        if (inventoryPanel == null || Time.timeScale <= 0f)
            return;

        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.iKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame)
        {
            if (IsOpen)
                ClosePanel();
            else if (!InventoryBlocked())
                OpenPanel();
            return;
        }

        if (!IsOpen || _orderedKeys.Count == 0)
            return;

        if (keyboard.upArrowKey.wasPressedThisFrame)
        {
            MoveSelection(-1);
        }
        else if (keyboard.downArrowKey.wasPressedThisFrame)
        {
            MoveSelection(1);
        }
        else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
        {
            if (!string.IsNullOrEmpty(_selectedItemName) && CanUse(_selectedItemName))
                HandleUse(_selectedItemName);
        }
    }

    public void OpenPanel()
    {
        if (inventoryPanel == null)
            return;

        UIInputState.EnsureEventSystem();
        UIInputState.EnsureGraphicRaycaster(inventoryPanel.transform);
        EnsureInteractableCanvasGroup(inventoryPanel);

        _statusHint = null;
        inventoryPanel.SetActive(true);
        inventoryPanel.transform.SetAsLastSibling();
        RebuildRows();
        UIInputState.Push(this, ClosePanel);
    }

    public void ClosePanel()
    {
        if (inventoryPanel == null)
            return;

        _statusHint = null;
        inventoryPanel.SetActive(false);
        UIInputState.Pop(this);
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

    public Dictionary<string, int> CaptureContents() => new Dictionary<string, int>(_items);

    public void RestoreContents(IDictionary<string, int> contents)
    {
        _items.Clear();
        if (contents != null) foreach (KeyValuePair<string, int> entry in contents) if (!string.IsNullOrEmpty(entry.Key) && entry.Value > 0) _items[entry.Key] = entry.Value;
        RefreshUI();
        OnInventoryChanged?.Invoke();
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
                sb.AppendLine($"{kvp.Key}: {kvp.Value}");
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

        _orderedKeys.Clear();

        if (_items.Count == 0)
        {
            _selectedItemName = null;
            _statusHint = null;
            CreateLabelRow("(Inventory is empty)");
            return;
        }

        foreach (var kvp in _items)
            _orderedKeys.Add(kvp.Key);

        if (string.IsNullOrEmpty(_selectedItemName) || !_items.ContainsKey(_selectedItemName))
        {
            _selectedItemName = _orderedKeys[0];
            _statusHint = null;
        }

        foreach (var kvp in _items)
            CreateItemRow(kvp.Key, kvp.Value);

        if (!string.IsNullOrEmpty(_selectedItemName) && _items.TryGetValue(_selectedItemName, out int selectedCount))
            CreateSelectedActions(_selectedItemName, selectedCount);
    }

    private void MoveSelection(int delta)
    {
        if (_orderedKeys.Count == 0)
            return;

        int currentIndex = string.IsNullOrEmpty(_selectedItemName)
            ? 0
            : _orderedKeys.IndexOf(_selectedItemName);
        if (currentIndex < 0)
            currentIndex = 0;

        int nextIndex = (currentIndex + delta + _orderedKeys.Count) % _orderedKeys.Count;
        SelectItem(_orderedKeys[nextIndex]);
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
        var rowImage = row.GetComponent<Image>();
        rowImage.color = itemName == _selectedItemName
            ? new Color(0.22f, 0.34f, 0.22f, 0.98f)
            : new Color(0.14f, 0.16f, 0.14f, 0.9f);
        var rowButton = row.AddComponent<Button>();
        rowButton.targetGraphic = rowImage;
        rowButton.onClick.AddListener(() => SelectItem(itemName));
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
        string desc = GetDescription(itemName);
        tmp.text = string.IsNullOrEmpty(desc)
            ? $"{itemName} x{count}"
            : $"{itemName} x{count}  <color=#B8C4B8><size=16>— {desc}</size></color>";
        tmp.fontSize = 21f;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        if (inventoryText != null && inventoryText.font != null)
            tmp.font = inventoryText.font;

        tmp.raycastTarget = false;
    }

    private void SelectItem(string itemName)
    {
        if (_selectedItemName != itemName)
            _statusHint = null;
        _selectedItemName = itemName;
        RebuildRows();
    }

    private void CreateSelectedActions(string itemName, int count)
    {
        var row = new GameObject("SelectedItemActions", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(itemListContainer, false);
        row.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.08f, 0.96f);
        var layout = row.AddComponent<LayoutElement>();
        layout.preferredHeight = 68f;

        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(12, 12, 8, 8);
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        var infoGo = new GameObject("SelectedInfo", typeof(RectTransform), typeof(VerticalLayoutGroup));
        infoGo.transform.SetParent(row.transform, false);
        var infoElem = infoGo.AddComponent<LayoutElement>();
        infoElem.flexibleWidth = 1f;
        var vlg = infoGo.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 2f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var titleGo = new GameObject("SelectedItem", typeof(RectTransform));
        titleGo.transform.SetParent(infoGo.transform, false);
        var titleElem = titleGo.AddComponent<LayoutElement>();
        titleElem.preferredHeight = 24f;
        var label = titleGo.AddComponent<TextMeshProUGUI>();
        label.text = $"{itemName} x{count}";
        label.fontSize = 20f;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        if (inventoryText != null && inventoryText.font != null)
            label.font = inventoryText.font;
        label.raycastTarget = false;

        var descGo = new GameObject("SelectedDescription", typeof(RectTransform));
        descGo.transform.SetParent(infoGo.transform, false);
        var descElem = descGo.AddComponent<LayoutElement>();
        descElem.preferredHeight = 20f;
        var descTmp = descGo.AddComponent<TextMeshProUGUI>();
        descTmp.text = !string.IsNullOrEmpty(_statusHint) ? _statusHint : GetDescription(itemName);
        descTmp.fontSize = 15f;
        descTmp.color = !string.IsNullOrEmpty(_statusHint)
            ? new Color(1f, 0.88f, 0.45f)
            : new Color(0.75f, 0.82f, 0.75f);
        descTmp.alignment = TextAlignmentOptions.MidlineLeft;
        descTmp.textWrappingMode = TextWrappingModes.NoWrap;
        descTmp.overflowMode = TextOverflowModes.Ellipsis;
        if (inventoryText != null && inventoryText.font != null)
            descTmp.font = inventoryText.font;
        descTmp.raycastTarget = false;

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
        tmp.raycastTarget = false;
        if (inventoryText != null && inventoryText.font != null)
            tmp.font = inventoryText.font;
    }

    private static bool CanUse(string itemName)
    {
        return itemName == "Bandages"
            || itemName == "Bandage"
            || itemName == "Medkit"
            || itemName == "Painkillers"
            || itemName == "Water"
            || itemName == "Water Bottle"
            || itemName == "Chocolates"
            || itemName == "Canned Rations"
            || itemName == "Cooked Meat"
            || itemName == "Map"
            || itemName == "Compass"
            || itemName == "Instruction Book"
            || itemName == "Lighter"
            || itemName == "Crossbow";
    }

    private void HandleUse(string itemName)
    {
        if (vitals == null)
            vitals = GetComponent<PlayerVitals>();

        if (vitals != null)
        {
            string vitalsKey = itemName == "Water" ? "Water Bottle" : itemName;
            if (vitals.TryUseItem(vitalsKey))
            {
                _statusHint = $"Used {itemName}.";
                if (IsOpen)
                    RebuildRows();
                return;
            }
        }

        if (itemName == "Map")
        {
            if (mapUi != null)
            {
                ClosePanel();
                mapUi.Open();
                return;
            }
        }

        if (itemName == "Instruction Book")
        {
            if (bookUi != null)
            {
                ClosePanel();
                bookUi.Open();
                return;
            }
        }

        if (itemName == "Compass")
        {
            if (compass != null)
                compass.EnableCompass();
            _statusHint = "Compass active on top HUD.";
            RebuildRows();
            return;
        }

        if (itemName == "Lighter")
        {
            _statusHint = "Lighter ready — used to light campfires and bonfires.";
            RebuildRows();
            return;
        }

        if (itemName == "Crossbow")
        {
            if (weaponCombat == null)
                weaponCombat = GetComponentInParent<WeaponCombatController>();
            if (weaponCombat != null)
            {
                weaponCombat.ToggleCrossbowFromInventory();
                ClosePanel();
                return;
            }

            int bolts = GetCount("Crossbow Bolts");
            _statusHint = bolts > 0
                ? $"Crossbow ready ({bolts} bolts) — RMB aim, LMB shoot."
                : "Crossbow ready (no bolts) — use again to stow.";
            RebuildRows();
        }
    }

    private static string GetDescription(string itemName)
    {
        switch (itemName)
        {
            case "Map": return "Shows island landmarks and your objective.";
            case "Compass": return "Displays cardinal heading on the top HUD.";
            case "Bandages": return "Restores 25 Health.";
            case "Bandage": return "Restores 25 Health.";
            case "Medkit": return "Restores 60 Health.";
            case "Painkillers": return "Restores 35 Health.";
            case "Water":
            case "Water Bottle": return "Restores 30 Stamina.";
            case "Chocolates": return "Restores 15 Health and 25 Stamina.";
            case "Canned Rations": return "Restores 30 Health and 45 Stamina.";
            case "Cooked Meat": return "Restores 30 Health and 30 Stamina.";
            case "Raw Meat": return "Cook it at a lit bonfire.";
            case "Instruction Book": return "Field manual with survival notes.";
            case "Lighter": return "Lights campfires and bonfires.";
            case "Crossbow": return "Silent ranged weapon. Use to equip or stow; RMB aims and LMB shoots.";
            case "Crossbow Bolts": return "Ammunition for the Crossbow.";
            case "Stick": return "Crafting material for splints and fires.";
            case "Power Battery": return "Restores power to facility terminals.";
            case "Radio Battery": return "Powers the rescue radio beacon.";
            default: return "Collected survival item.";
        }
    }

    private static bool InventoryBlocked()
    {
        return Act1FlowManager.BlocksGameplay || Act1FlowManager.MapIsOpen
            || Act2FlowManager.BlocksGameplay || Act2FlowManager.MapIsOpen
            || Act2IslandFlowManager.BlocksGameplay || Act2IslandFlowManager.MapIsOpen
            || Act3FlowManager.BlocksGameplay || Act3FlowManager.MapIsOpen
            || Act4FlowManager.BlocksGameplay || Act4FlowManager.MapIsOpen;
    }

    private static void EnsureInteractableCanvasGroup(GameObject panel)
    {
        if (panel == null)
            return;
        CanvasGroup cg = panel.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.interactable = true;
            cg.blocksRaycasts = true;
        }
    }
}
