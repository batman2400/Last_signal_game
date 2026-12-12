using UnityEngine;

/// <summary>World representation of the distinct Power Battery used by the University PowerBox.</summary>
public sealed class BatteryCarry : MonoBehaviour, IInteractable
{
    public const string ItemName = "Power Battery";

    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private Transform courtDropPoint;
    [SerializeField] private string pickupPrompt = "Press E to pick up Power Battery";

    private GameStateManager _state;
    private Collider[] _colliders;
    private Renderer[] _renderers;

    private void Awake()
    {
        _state = GameStateManager.Instance;
        _colliders = GetComponentsInChildren<Collider>(true);
        _renderers = GetComponentsInChildren<Renderer>(true);
        ApplySavedLocation();
    }

    public string GetPromptText()
    {
        return IsWorldPickup() ? pickupPrompt : string.Empty;
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (!IsWorldPickup() || interactor == null)
            return;

        SimpleInventory playerInventory = interactor.GetComponent<SimpleInventory>();
        if (playerInventory == null)
            return;

        inventory = playerInventory;
        inventory.AddItem(ItemName, 1);
        if (_state != null)
            _state.SetPowerBatteryState(GameStateManager.PowerBatteryLocation.Carried);
        SetWorldVisible(false);
    }

    public bool DropAt(Vector3 position)
    {
        if (inventory == null || !inventory.RemoveItem(ItemName, 1))
            return false;

        transform.position = position;
        SetWorldVisible(true);
        if (_state != null)
            _state.SetPowerBatteryState(GameStateManager.PowerBatteryLocation.DroppedAtCourt, position);
        return true;
    }

    public bool DropAtCourt()
    {
        return courtDropPoint != null && DropAt(courtDropPoint.position);
    }

    public void MarkDelivered()
    {
        SetWorldVisible(false);
        if (_state != null)
            _state.SetPowerBatteryState(GameStateManager.PowerBatteryLocation.Delivered);
    }

    private bool IsWorldPickup()
    {
        if (_state == null)
            _state = GameStateManager.Instance;
        return _state == null
            || _state.PowerBatteryState == GameStateManager.PowerBatteryLocation.Rawlins
            || _state.PowerBatteryState == GameStateManager.PowerBatteryLocation.DroppedAtCourt;
    }

    private void ApplySavedLocation()
    {
        if (_state == null)
            return;

        switch (_state.PowerBatteryState)
        {
            case GameStateManager.PowerBatteryLocation.Rawlins:
                SetWorldVisible(true);
                break;
            case GameStateManager.PowerBatteryLocation.DroppedAtCourt:
                transform.position = _state.PowerBatteryDropPosition;
                SetWorldVisible(true);
                break;
            default:
                SetWorldVisible(false);
                break;
        }
    }

    private void SetWorldVisible(bool visible)
    {
        for (int i = 0; i < _colliders.Length; i++)
            if (_colliders[i] != null) _colliders[i].enabled = visible;
        for (int i = 0; i < _renderers.Length; i++)
            if (_renderers[i] != null) _renderers[i].enabled = visible;
    }
}
