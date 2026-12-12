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

            Vector3 toCenter = hit.collider.bounds.center - ray.origin;
            float distToCenter = toCenter.magnitude;
            if (distToCenter > 0.01f && Physics.Raycast(
                ray.origin,
                toCenter / distToCenter,
                out RaycastHit losHit,
                distToCenter,
                interactableLayers,
                QueryTriggerInteraction.Ignore))
            {
                if (!losHit.collider.transform.IsChildOf(transform)
                    && losHit.collider.GetComponentInParent<IInteractable>() != interactable
                    && losHit.distance < distToCenter - 0.1f)
                {
                    continue;
                }
            }

            if (hit.distance < bestDistance)
            {
                bestDistance = hit.distance;
                bestTarget = interactable;
            }
        }

        return bestTarget;
    }

}
