using StarterAssets;
using UnityEngine;
using UnityEngine.Events;

public class VietnameseTrap : MonoBehaviour
{
    [SerializeField] private Act1FlowManager flow;
    [SerializeField] private GameObject leafCover;

    public UnityEvent onTrapTriggered;

    private bool _fired;

    private void OnTriggerEnter(Collider other)
    {
        if (_fired || other == null)
            return;

        var controller = other.GetComponentInParent<FirstPersonController>();
        if (controller == null)
            return;

        _fired = true;
        controller.enabled = false;
        if (leafCover != null)
            leafCover.SetActive(false);

        onTrapTriggered?.Invoke();
        if (flow != null)
            flow.FailAndReload("You fell into a Vietnamese trap!", true);
    }
}
