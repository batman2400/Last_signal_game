using UnityEngine;

/// <summary>Reveals the Rangepost supply pickups when the player opens the crate.</summary>
public class SupplyCrate : MonoBehaviour, IInteractable
{
    [SerializeField] private Transform contentsRoot;
    [SerializeField] private string prompt = "Press E to open supply crate";

    private bool _opened;

    private void Awake()
    {
        if (contentsRoot == null)
            contentsRoot = FindContents(transform);
        EnsureInteractableCollider();
    }

    public void ConfigureContents(Transform root)
    {
        contentsRoot = root;
        EnsureInteractableCollider();
    }

    public string GetPromptText()
    {
        return _opened ? "Supply crate is open" : prompt;
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (_opened || contentsRoot == null)
            return;

        _opened = true;

        // Raise the supplies from inside the closed crate onto its open top,
        // where they can be collected by walking into them.
        int index = 0;
        foreach (PickupItem pickup in contentsRoot.GetComponentsInChildren<PickupItem>(true))
        {
            if (pickup == null)
                continue;

            Transform item = pickup.transform;
            item.gameObject.SetActive(true);
            int column = index % 3;
            int row = index / 3;
            item.localPosition = new Vector3((column - 1) * 0.24f, 0.68f, (row - 0.5f) * 0.24f);
            index++;
        }

        contentsRoot.gameObject.SetActive(true);
    }

    private void EnsureInteractableCollider()
    {
        Collider crateCollider = GetComponent<Collider>();
        if (crateCollider == null)
        {
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.3f, 0f);
            box.size = new Vector3(0.82f, 0.62f, 0.82f);
            crateCollider = box;
        }

        crateCollider.enabled = true;
        crateCollider.isTrigger = false;
    }

    private static Transform FindContents(Transform root)
    {
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child.name == "Contents")
                return child;

            Transform nested = FindContents(child);
            if (nested != null)
                return nested;
        }

        return null;
    }
}
