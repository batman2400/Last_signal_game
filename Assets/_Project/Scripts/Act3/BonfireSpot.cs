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
    [SerializeField] private GameplayHint gameplayHint;

    public UnityEvent onCampfireLit;

    private bool _lit;

    public bool IsLit => _lit;
    public bool HasReferences => flame != null && fireLight != null && embers != null;

    private void Awake()
    {
        if (gameplayHint == null)
            gameplayHint = FindAnyObjectByType<GameplayHint>(FindObjectsInactive.Include);
    }

    public string GetPromptText()
    {
        if (_lit && Inventory != null && Inventory.GetCount(rawMeatItemName) > 0) return "Press E to cook Raw Meat";
        if (_lit) return "Campfire is burning";
        int rawMeat = Inventory != null ? Inventory.GetCount(rawMeatItemName) : 0;
        if (rawMeat < 1) return "Place Raw Meat on the fire";
        int lighter = Inventory != null ? Inventory.GetCount(lighterItemName) : 0;
        if (lighter < 1) return "Need a Lighter to light the fire";
        return "Press E to cook Raw Meat";
    }

    public SimpleInventory Inventory { get; set; }

    public void Interact(PlayerInteractor interactor)
    {
        if (Inventory == null) return;
        if (Inventory.GetCount(rawMeatItemName) < 1)
        {
            gameplayHint?.Show("You need Raw Meat");
            return;
        }
        if (Inventory.GetCount(lighterItemName) < 1)
        {
            gameplayHint?.Show("You need a Lighter");
            return;
        }
        if (!Inventory.RemoveItem(rawMeatItemName, 1)) return;
        bool firstLighting = !_lit;
        _lit = true;
        if (firstLighting)
        {
            if (flame != null) flame.SetActive(true);
            if (fireLight != null) fireLight.enabled = true;
            if (embers != null) embers.Play(true);
            if (sfx != null) sfx.PlayCampfire();
        }
        Inventory.AddItem(cookedMeatItemName, 1);
        if (firstLighting) onCampfireLit?.Invoke();
    }
}
