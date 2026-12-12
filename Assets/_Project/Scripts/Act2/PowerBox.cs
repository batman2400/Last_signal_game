using UnityEngine;
using UnityEngine.Events;

/// <summary>Consumes the Act 2 Power Battery and restores university power.</summary>
public sealed class PowerBox : MonoBehaviour, IInteractable
{
    [SerializeField] private string batteryItemName = "Power Battery";
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private UniversityEntrance entrance;
    [SerializeField] private Light indicatorLight;
    [SerializeField] private Renderer indicatorRenderer;
    [SerializeField] private Light[] buildingLights;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private Color poweredColor = new Color(0.3f, 0.95f, 0.65f, 1f);
    [SerializeField] public UnityEvent onPowerRestored = new UnityEvent();

    private bool _powered;

    public bool IsPowered => _powered;

    private void Awake()
    {
        if (inventory == null)
        {
            PlayerInteractor interactor = FindAnyObjectByType<PlayerInteractor>();
            if (interactor != null)
                inventory = interactor.GetComponent<SimpleInventory>();
        }

        GameStateManager state = GameStateManager.Instance;
        if (state != null && (state.DoorPowered || state.Act2PowerRestored))
            ApplyPower(false);
        else
            SetPowerVisuals(false);
    }

    public string GetPromptText()
    {
        if (_powered)
            return "University power is online";
        return inventory != null && inventory.GetCount(batteryItemName) > 0
            ? "Press E to install the Power Battery"
            : "Needs a battery";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (_powered || interactor == null)
            return;

        SimpleInventory playerInventory = interactor.GetComponent<SimpleInventory>();
        if (playerInventory == null || !playerInventory.RemoveItem(batteryItemName, 1))
            return;

        GameStateManager state = GameStateManager.Instance;
        if (state != null)
        {
            state.MarkAct2PowerRestored();
            state.SetPowerBatteryState(GameStateManager.PowerBatteryLocation.Delivered);
        }
        ApplyPower(true);
        onPowerRestored?.Invoke();
    }

    private void ApplyPower(bool playCue)
    {
        _powered = true;
        SetPowerVisuals(true);
        if (entrance != null)
            entrance.Unlock();
        if (playCue && sfx != null)
            sfx.PlayPowerUp();
    }

    private void SetPowerVisuals(bool powered)
    {
        if (indicatorLight != null)
        {
            indicatorLight.enabled = powered;
            if (powered)
            {
                indicatorLight.color = poweredColor;
                indicatorLight.intensity = 1.2f;
            }
        }

        if (indicatorRenderer != null)
        {
            Material material = indicatorRenderer.material;
            Color color = powered ? poweredColor : new Color(0.24f, 0.05f, 0.04f, 1f);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", powered ? color * 1.5f : Color.black);
            }
        }

        if (buildingLights == null)
            return;
        for (int i = 0; i < buildingLights.Length; i++)
        {
            if (buildingLights[i] != null)
                buildingLights[i].enabled = powered;
        }
    }
}
