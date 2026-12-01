using StarterAssets;
using UnityEngine;
using UnityEngine.Events;

public class StoryDiscoveryTrigger : MonoBehaviour, IInteractable
{
    [SerializeField] private string subtitle;
    [SerializeField] private string interactPrompt = "Press E to look closer";
    [SerializeField] private bool discoverOnTrigger = true;
    [SerializeField] private bool discoverOnInteract;
    [SerializeField] private bool playSting;
    [SerializeField] private Act2FlowManager flow;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] public UnityEvent onDiscovered = new UnityEvent();

    private bool _discovered;

    public bool IsDiscovered => _discovered;

    public string GetPromptText()
    {
        if (!discoverOnInteract || _discovered)
            return string.Empty;
        return interactPrompt;
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (!discoverOnInteract)
            return;
        Discover();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!discoverOnTrigger || other == null)
            return;
        if (other.GetComponentInParent<FirstPersonController>() == null)
            return;
        Discover();
    }

    private void Discover()
    {
        if (_discovered)
            return;

        _discovered = true;
        if (flow != null && !string.IsNullOrEmpty(subtitle))
            flow.ShowSubtitle(subtitle);
        if (playSting && sfx != null)
            sfx.PlayHorrorSting();

        onDiscovered?.Invoke();
    }
}
