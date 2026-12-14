using UnityEngine;
using UnityEngine.Events;

public class PickupItem : MonoBehaviour, IInteractable
{
    [SerializeField] private string itemName = "Item";
    [Tooltip("Optional player-facing name. Inventory keeps itemName; prompts use this when set.")]
    [SerializeField] private string displayName = string.Empty;
    [SerializeField] private int amount = 1;
    [SerializeField] private SimpleSfxPlayer pickupSfx;
    public UnityEvent onPickup;

    private bool _collected;

    public string ItemName => itemName;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? itemName : displayName;

    public void Configure(string inventoryName, int count, string promptName)
    {
        itemName = inventoryName;
        amount = Mathf.Max(1, count);
        displayName = promptName;
    }

    private void Awake()
    {
        // Pickups should be detected by player contact without acting as solid obstacles.
        Collider[] colliders = GetComponents<Collider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
            {
                colliders[i].isTrigger = true;
                colliders[i].enabled = true;
            }
        }
    }

    public string GetPromptText()
    {
        return itemName == "Raw Meat" ? "Press E to take Raw Meat" : $"E - Take {DisplayName}";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (interactor == null || _collected || !interactor.CanReach(transform))
            return;

        var inventory = interactor.GetComponent<SimpleInventory>();
        if (inventory == null)
            inventory = interactor.GetComponentInParent<SimpleInventory>();
        if (inventory == null)
            inventory = interactor.transform.root.GetComponentInChildren<SimpleInventory>(true);
        Collect(inventory);
    }

    private void Collect(SimpleInventory inventory)
    {
        if (_collected || inventory == null)
            return;

        _collected = true;
        inventory.AddItem(itemName, amount);

        onPickup?.Invoke();
        if (pickupSfx != null)
            pickupSfx.PlayPickup();
        Destroy(gameObject);
    }
}
