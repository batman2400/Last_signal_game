using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private float interactRange = 2.5f;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private LayerMask interactableLayers = ~0;
    [SerializeField] private GameObject winPanel;

    private void Update()
    {
        if (winPanel != null && winPanel.activeInHierarchy)
        {
            if (promptText != null)
            {
                promptText.text = string.Empty;
                promptText.enabled = false;
            }
            return;
        }

        IInteractable nearest = FindNearestInteractable();

        if (promptText != null)
        {
            if (nearest != null)
            {
                promptText.text = nearest.GetPromptText();
                promptText.enabled = true;
            }
            else
            {
                promptText.text = string.Empty;
                promptText.enabled = false;
            }
        }

        if (nearest != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            nearest.Interact(this);
        }
    }

    private IInteractable FindNearestInteractable()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, interactRange, interactableLayers);
        IInteractable nearest = null;
        float nearestSqrDist = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            var interactable = hits[i].GetComponentInParent<IInteractable>();
            if (interactable == null)
                continue;

            var behaviour = interactable as MonoBehaviour;
            if (behaviour == null || !behaviour.isActiveAndEnabled)
                continue;

            float sqrDist = (behaviour.transform.position - transform.position).sqrMagnitude;
            if (sqrDist < nearestSqrDist)
            {
                nearestSqrDist = sqrDist;
                nearest = interactable;
            }
        }

        return nearest;
    }
}
