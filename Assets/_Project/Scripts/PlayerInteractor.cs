using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private float interactRange = 3.2f;
    [SerializeField] private float interactRadius = 0.2f;
    [SerializeField] private Camera viewCamera;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private GameObject crosshair;
    [SerializeField] private LayerMask interactableLayers = ~0;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject[] hideWhenActive;

    private readonly RaycastHit[] _hitBuffer = new RaycastHit[16];

    private void Awake()
    {
        if (viewCamera == null)
            viewCamera = GetComponentInChildren<Camera>(true);
        if (viewCamera == null)
            viewCamera = Camera.main;
    }

    private bool OverlayBlocking()
    {
        if (winPanel != null && winPanel.activeInHierarchy)
            return true;

        if (hideWhenActive == null)
            return false;

        for (int i = 0; i < hideWhenActive.Length; i++)
        {
            if (hideWhenActive[i] != null && hideWhenActive[i].activeInHierarchy)
                return true;
        }

        return false;
    }

    private void Update()
    {
        if (OverlayBlocking())
        {
            if (promptText != null)
            {
                promptText.text = string.Empty;
                promptText.enabled = false;
            }

            if (crosshair != null && crosshair.activeSelf)
                crosshair.SetActive(false);

            return;
        }

        if (crosshair != null && !crosshair.activeSelf)
            crosshair.SetActive(true);

        IInteractable target = FindLookedAtInteractable();

        if (promptText != null)
        {
            if (target != null)
            {
                promptText.text = target.GetPromptText();
                promptText.enabled = true;
            }
            else
            {
                promptText.text = string.Empty;
                promptText.enabled = false;
            }
        }

        if (target != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            target.Interact(this);
        }
    }

    private IInteractable FindLookedAtInteractable()
    {
        if (viewCamera == null)
            return null;

        Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        int hitCount = Physics.SphereCastNonAlloc(
            ray,
            interactRadius,
            _hitBuffer,
            interactRange,
            interactableLayers,
            QueryTriggerInteraction.Collide);

        IInteractable bestTarget = null;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = _hitBuffer[i];
            if (hit.collider == null || hit.collider.transform.IsChildOf(transform))
                continue;

            var interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable == null)
                continue;

            var behaviour = interactable as MonoBehaviour;
            if (behaviour == null || !behaviour.isActiveAndEnabled)
                continue;

            if (!CanReach(hit.collider.transform))
                continue;

            if (hit.distance < bestDistance)
            {
                bestDistance = hit.distance;
                bestTarget = interactable;
            }
        }

        return bestTarget;
    }

    public bool CanReach(Transform target)
    {
        if (target == null || viewCamera == null || interactRange <= 0f)
            return false;
        Collider targetCollider = target.GetComponent<Collider>();
        if (targetCollider == null)
            return false;

        Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 point = targetCollider.bounds.ClosestPoint(ray.origin);
        Vector3 toPoint = point - ray.origin;
        float distance = toPoint.magnitude;
        if (distance > interactRange)
            return false;
        if (distance <= 0.01f)
            return true;

        int count = Physics.RaycastNonAlloc(ray.origin, toPoint / distance, _hitBuffer,
            distance + 0.05f, interactableLayers, QueryTriggerInteraction.Ignore);
        float nearestBlocker = float.MaxValue;
        Collider nearestCollider = null;
        for (int i = 0; i < count; i++)
        {
            Collider collider = _hitBuffer[i].collider;
            if (collider == null || collider.transform == transform || collider.transform.IsChildOf(transform))
                continue;
            if (_hitBuffer[i].distance < nearestBlocker)
            {
                nearestBlocker = _hitBuffer[i].distance;
                nearestCollider = collider;
            }
        }

        if (nearestCollider == null
            || nearestCollider.transform == target
            || nearestCollider.transform.IsChildOf(target))
            return true;
        return nearestBlocker >= distance - 0.02f;
    }

}
