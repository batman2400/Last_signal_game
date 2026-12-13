using UnityEngine;
using UnityEngine.Events;

public class EndgameCommsTerminal : MonoBehaviour, IInteractable
{
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private MutilatedBearBossAI boss;
    [SerializeField] private Renderer indicatorRenderer;
    [SerializeField] private Light beaconLight;
    [SerializeField] private Color activeColor = new Color(0.15f, 0.95f, 0.3f, 1f);
    [SerializeField] private SimpleSfxPlayer sfx;

    public UnityEvent onSignalTransmitted = new UnityEvent();
    public bool IsTransmitted { get; private set; }

    private void Awake()
    {
        if (inventory == null)
            inventory = FindAnyObjectByType<SimpleInventory>();
        if (beaconLight != null)
            beaconLight.enabled = false;
    }

    public string GetPromptText()
    {
        if (IsTransmitted)
            return "Rescue Signal Transmitted to Australian Government!";

        if (boss != null && !boss.IsDead)
            return "Defeat the Mutilated Bear first";

        bool hasDevice = inventory != null && inventory.GetCount("Working Comms Device") > 0;
        return hasDevice
            ? "Press E to install Comms Device & transmit Rescue Signal"
            : "Missing Working Comms Device from Weapon Center";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (IsTransmitted)
            return;
        if (boss != null && !boss.IsDead)
            return;

        SimpleInventory inv = interactor != null ? interactor.GetComponent<SimpleInventory>() : null;
        if (inv == null)
            inv = inventory;
        if (inv == null || !inv.RemoveItem("Working Comms Device", 1))
            return;

        IsTransmitted = true;

        if (indicatorRenderer != null)
        {
            Material mat = indicatorRenderer.material;
            mat.SetColor("_BaseColor", activeColor);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", activeColor);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", activeColor * 2f);
        }

        if (beaconLight != null)
            beaconLight.enabled = true;
        if (sfx != null)
            sfx.PlayRescueTransmission();

        onSignalTransmitted?.Invoke();
    }
}
