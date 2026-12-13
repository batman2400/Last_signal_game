using UnityEngine;
using UnityEngine.Events;

public class BurialSite : MonoBehaviour, IInteractable
{
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private string requiredItem = "Shovel";
    [SerializeField] private GameObject dugGraveVisual;
    [SerializeField] private ParticleSystem dirtParticles;
    [SerializeField] private Act3FlowManager flow;
    [SerializeField] private SimpleSfxPlayer sfx;

    public UnityEvent onGraveDug = new UnityEvent();
    public bool IsDug { get; private set; }

    private bool _digging;

    private void Start()
    {
        if (dugGraveVisual != null)
            dugGraveVisual.SetActive(false);
    }

    public string GetPromptText()
    {
        if (IsDug || _digging)
            return string.Empty;

        bool hasShovel = inventory != null && inventory.GetCount(requiredItem) > 0;
        return hasShovel
            ? "Press E to dig a grave for your parents"
            : "Parents' bodies — Find a Shovel nearby first";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (IsDug || _digging)
            return;

        SimpleInventory inv = interactor != null ? interactor.GetComponent<SimpleInventory>() : null;
        if (inv == null)
            inv = inventory;
        if (inv == null || inv.GetCount(requiredItem) <= 0)
            return;

        _digging = true;
        if (flow != null)
            flow.PlayGraveSequence(CompleteDig);
        else
            CompleteDig();
    }

    public void RevealDugVisual()
    {
        if (dugGraveVisual != null)
            dugGraveVisual.SetActive(true);
        if (dirtParticles != null)
            dirtParticles.Play(true);
        if (sfx != null)
            sfx.PlayDig();
    }

    private void CompleteDig()
    {
        _digging = false;
        IsDug = true;
        RevealDugVisual();
        onGraveDug?.Invoke();
    }
}
