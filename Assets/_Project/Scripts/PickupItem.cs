using UnityEngine;
using UnityEngine.Events;

public class PickupItem : MonoBehaviour, IInteractable
{
    [SerializeField] private string itemName = "Item";
    [SerializeField] private int amount = 1;
    [SerializeField] private SimpleSfxPlayer pickupSfx;
    public UnityEvent onPickup;

    private bool _collected;

    public string ItemName => itemName;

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
        return $"E - Take {itemName}";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (interactor == null || _collected)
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
