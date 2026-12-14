using UnityEngine;

public sealed class Act4IslandInteractable : MonoBehaviour, IInteractable
{
    public enum TargetKind { Door, PowerBox }

    [SerializeField] private TargetKind targetKind;
    [SerializeField] private Act4IslandFlowManager flow;
    [SerializeField] private string prompt;

    public string GetPromptText() => string.IsNullOrEmpty(prompt) ? "E  Inspect" : prompt;

    public void Interact(PlayerInteractor interactor)
    {
        if (flow == null)
            flow = Act4IslandFlowManager.Instance;
        if (flow == null)
            return;

        if (targetKind == TargetKind.Door)
            flow.InspectDoor();
        else
            flow.InspectPowerBox();
    }
}
