using UnityEngine;
using UnityEngine.Events;

public class PickupItem : MonoBehaviour, IInteractable
{
    [SerializeField] private string itemName = "Item";
    [SerializeField] private int amount = 1;
    [SerializeField] private SimpleSfxPlayer pickupSfx;
    public UnityEvent onPickup;

    public string GetPromptText()
    {
        return $"Press E to pick up {itemName}";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (interactor == null)
            return;

        var inventory = interactor.GetComponent<SimpleInventory>();
        if (inventory != null)
        {
            inventory.AddItem(itemName, amount);
        }

        onPickup?.Invoke();
        if (pickupSfx != null)
            pickupSfx.PlayPickup();
        Destroy(gameObject);
    }
}
