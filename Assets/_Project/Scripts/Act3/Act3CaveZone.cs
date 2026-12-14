using StarterAssets;
using UnityEngine;

public sealed class Act3CaveZone : MonoBehaviour
{
    [SerializeField] private Act3IslandFlowManager flow;

    private void OnTriggerEnter(Collider other)
    {
        if (flow != null && other.GetComponentInParent<FirstPersonController>() != null)
            flow.OnEnteredCave();
    }
}
