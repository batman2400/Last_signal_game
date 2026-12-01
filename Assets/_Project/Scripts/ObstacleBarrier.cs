using System;
using UnityEngine;
using UnityEngine.Events;

public class ObstacleBarrier : MonoBehaviour, IInteractable
{
    [SerializeField] private string requiredItem = "Machete";
    [SerializeField] private SimpleInventory playerInventory;
    [SerializeField] private string blockedPrompt = "Blocked by thick vines (Need Machete)";
    [SerializeField] private string clearPrompt = "Press E to cut vines with Machete";
    [SerializeField] private UnityEvent onBarrierCleared;

    public event Action OnBarrierCleared;
    public bool IsCleared { get; private set; }

    private void Awake()
    {
        if (playerInventory == null)
            playerInventory = FindFirstObjectByType<SimpleInventory>();
    }

    public string GetPromptText()
    {
        bool hasItem = playerInventory != null && playerInventory.GetCount(requiredItem) >= 1;
        return hasItem ? clearPrompt : blockedPrompt;
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (IsCleared)
            return;

        SimpleInventory inv = interactor != null ? interactor.GetComponent<SimpleInventory>() : null;
        if (inv == null)
            inv = playerInventory;

        if (inv == null || inv.GetCount(requiredItem) < 1)
            return;

        IsCleared = true;
        onBarrierCleared?.Invoke();
        OnBarrierCleared?.Invoke();
        gameObject.SetActive(false);
    }
}
