using UnityEngine;

public class LadyCaptainNPC : MonoBehaviour, IInteractable
{
    [SerializeField] private Act3FlowManager flow;
    [SerializeField] private GameObject standingVisual;
    [SerializeField] private GameObject collapsedVisual;
    [SerializeField] private GameObject arrowProp;
    [SerializeField] private Transform campStandPoint;

    private bool _campStarted;
    private bool _fallen;

    private void Start()
    {
        if (standingVisual != null) standingVisual.SetActive(true);
        if (collapsedVisual != null) collapsedVisual.SetActive(false);
        if (arrowProp != null) arrowProp.SetActive(false);
    }

    public string GetPromptText()
    {
        if (_fallen)
            return "Captain Elena (Fallen)";
        if (_campStarted)
            return string.Empty;
        if (flow != null && !flow.IsGraveDug)
            return "Captain Elena — Bury your parents at the crash site first";

        return "Press E to make camp with Captain Elena";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (_campStarted || _fallen)
            return;

        if (flow != null)
            flow.TryStartCampAndAmbush();
    }

    public void MoveToCamp()
    {
        _campStarted = true;
        if (campStandPoint != null)
            transform.SetPositionAndRotation(campStandPoint.position, campStandPoint.rotation);
    }

    public void TriggerArrowCollapse()
    {
        _fallen = true;
        if (standingVisual != null) standingVisual.SetActive(false);
        if (collapsedVisual != null) collapsedVisual.SetActive(true);
        if (arrowProp != null) arrowProp.SetActive(true);
    }
}
