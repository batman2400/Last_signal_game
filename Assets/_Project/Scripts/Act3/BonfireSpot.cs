using UnityEngine;
using UnityEngine.Events;

public class BonfireSpot : MonoBehaviour, IInteractable
{
    [SerializeField] private GameObject flame;
    [SerializeField] private Light fireLight;
    [SerializeField] private ParticleSystem embers;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private string lighterItemName = "Lighter";
    [SerializeField] private string rawMeatItemName = "Raw Meat";
    [SerializeField] private string cookedMeatItemName = "Cooked Meat";

    public UnityEvent onCampfireLit;

    private bool _lit;
    private bool _hasRawMeat;

    public bool IsLit => _lit;

    public string GetPromptText()
    {
        if (_lit) return "Campfire is burning";
        int lighter = Inventory != null ? Inventory.GetCount(lighterItemName) : 0;
        int rawMeat = Inventory != null ? Inventory.GetCount(rawMeatItemName) : 0;
        if (lighter < 1) return "Need a Lighter to light the fire";
        if (rawMeat < 1) return "Place Raw Meat on the fire";
        return "Press E to cook Raw Meat";
    }

    public SimpleInventory Inventory { get; set; }

    public void Interact(PlayerInteractor interactor)
    {
        if (_lit) return;
        if (Inventory == null) return;
        if (!Inventory.RemoveItem(lighterItemName, 1)) return;
        if (!Inventory.RemoveItem(rawMeatItemName, 1)) return;

        _lit = true;
        if (flame != null) flame.SetActive(true);
        if (fireLight != null) fireLight.enabled = true;
        if (embers != null) embers.Play(true);
        if (sfx != null) sfx.PlayCampfire();

        Inventory.AddItem(cookedMeatItemName, 1);
        onCampfireLit?.Invoke();
    }
}