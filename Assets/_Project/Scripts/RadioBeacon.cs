using System;
using UnityEngine;
using UnityEngine.Events;

public class RadioBeacon : MonoBehaviour, IInteractable
{
    [SerializeField] private string requiredItem = "Radio Battery";
    [SerializeField] private SimpleInventory playerInventory;
    [SerializeField] private Renderer indicatorRenderer;
    [SerializeField] private Color poweredColor = new Color(0.15f, 0.95f, 0.25f, 1f);
    [SerializeField] private string unpoweredPrompt = "Radio unpowered (Need Radio Battery)";
    [SerializeField] private string readyPrompt = "Press E to insert Battery & send Rescue Signal";
    [SerializeField] private UnityEvent onSignalTransmitted;

    public event Action OnSignalTransmitted;
    public bool IsActivated { get; private set; }

    private void Awake()
    {
        if (playerInventory == null)
            playerInventory = FindFirstObjectByType<SimpleInventory>();
    }

    public string GetPromptText()
    {
        if (IsActivated)
            return "Rescue Signal Transmitted!";

        bool hasBattery = playerInventory != null && playerInventory.GetCount(requiredItem) >= 1;
        return hasBattery ? readyPrompt : unpoweredPrompt;
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (IsActivated)
            return;

        SimpleInventory inv = interactor != null ? interactor.GetComponent<SimpleInventory>() : null;
        if (inv == null)
            inv = playerInventory;

        if (inv == null || !inv.RemoveItem(requiredItem, 1))
            return;

        IsActivated = true;

        if (indicatorRenderer != null)
        {
            Material mat = indicatorRenderer.material;
            mat.SetColor("_BaseColor", poweredColor);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", poweredColor);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", poweredColor * 1.5f);
        }

        onSignalTransmitted?.Invoke();
        OnSignalTransmitted?.Invoke();
    }
}
