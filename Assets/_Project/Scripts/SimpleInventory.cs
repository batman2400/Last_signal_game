using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public class SimpleInventory : MonoBehaviour
{
    [SerializeField] private TMP_Text inventoryText;

    private readonly Dictionary<string, int> _items = new Dictionary<string, int>();

    public event Action OnInventoryChanged;

    private void Start()
    {
        RefreshUI();
    }

    public void AddItem(string itemName, int amount = 1)
    {
        if (string.IsNullOrEmpty(itemName) || amount <= 0)
            return;

        if (_items.TryGetValue(itemName, out int existing))
            _items[itemName] = existing + amount;
        else
            _items[itemName] = amount;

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
    }
}
