using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class WeaponCenterArmory : MonoBehaviour
{
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private PlayerVitals vitals;
    [SerializeField] private SimpleSfxPlayer sfx;

    public UnityEvent onArmoryEquipped = new UnityEvent();

    public bool HasFirearms => inventory != null && inventory.GetCount("Firearms") > 0;
    public bool HasSuit => inventory != null && inventory.GetCount("Tactical Suit") > 0;
    public bool HasGrenades => inventory != null && inventory.GetCount("Grenades") > 0;
    public bool HasComms => inventory != null && inventory.GetCount("Working Comms Device") > 0;
    public bool AllEquipped => HasFirearms && HasSuit && HasGrenades && HasComms;

    private bool _ammoGranted;
    private bool _grenadesTopped;
    private bool _suitEquipped;
    private bool _completed;

    private void Awake()
    {
        if (inventory == null)
            inventory = FindAnyObjectByType<SimpleInventory>();
        if (vitals == null)
            vitals = FindAnyObjectByType<PlayerVitals>();
    }

    private void OnEnable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged += Evaluate;
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= Evaluate;
    }

    private void Start()
    {
        Evaluate();
    }

    public string MissingSummary()
    {
        var missing = new List<string>(4);
        if (!HasFirearms) missing.Add("Firearms");
        if (!HasSuit) missing.Add("Tactical Suit");
        if (!HasGrenades) missing.Add("Grenades");
        if (!HasComms) missing.Add("Working Comms Device");
        return missing.Count > 0 ? string.Join(", ", missing) : "All gear collected";
    }

    private void Evaluate()
    {
        if (inventory == null)
            return;

        if (!_ammoGranted && HasFirearms)
        {
            _ammoGranted = true;
            if (inventory.GetCount("Ammo") < 60)
                inventory.AddItem("Ammo", 60 - inventory.GetCount("Ammo"));
            GameStateManager.Instance?.GrantGear("Firearms");
        }

        if (!_grenadesTopped && HasGrenades)
        {
            _grenadesTopped = true;
            int current = inventory.GetCount("Grenades");
            if (current < 6)
                inventory.AddItem("Grenades", 6 - current);
            GameStateManager.Instance?.GrantGear("Grenades");
        }

        if (!_suitEquipped && HasSuit)
        {
            _suitEquipped = true;
            if (vitals != null)
                vitals.EquipTacticalSuit(100f);
            if (sfx != null)
                sfx.PlayPowerUp();
            GameStateManager.Instance?.GrantGear("Tactical Suit");
        }

        if (HasComms)
            GameStateManager.Instance?.GrantGear("Working Comms Device");

        if (!_completed && AllEquipped)
        {
            _completed = true;
            onArmoryEquipped?.Invoke();
        }
    }
}
