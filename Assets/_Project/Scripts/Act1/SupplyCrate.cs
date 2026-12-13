using System;
using System.Collections;
using UnityEngine;

/// <summary>Reveals the Rangepost supply pickups when the player opens the crate.</summary>
public class SupplyCrate : MonoBehaviour, IInteractable
{
    [SerializeField] private Transform contentsRoot;
    [SerializeField] private Transform lidPivot;

    private bool _opened;
    private bool _opening;
    private Quaternion _closedLidRotation;

    public event Action Opened;
    public bool IsOpen => _opened;

    private void Awake()
    {
        if (contentsRoot == null)
            contentsRoot = FindContents(transform);
        EnsureInteractableCollider();
        EnsureLidPivot();
        if (lidPivot != null)
            _closedLidRotation = lidPivot.localRotation;
    }

    public void ConfigureContents(Transform root, Transform lid = null)
    {
        contentsRoot = root;
        if (lid != null)
            lidPivot = lid;
        else if (lidPivot == null)
            lidPivot = FindNamedChild(transform, "LidHinge");
        EnsureInteractableCollider();
        EnsureLidPivot();
        if (lidPivot != null)
            _closedLidRotation = lidPivot.localRotation;
    }

    public string GetPromptText()
    {
        if (_opened)
            return "Crate open";
        return _opening ? "Opening crate..." : "E - Open crate";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (_opened || _opening || contentsRoot == null || interactor == null || !interactor.CanReach(transform))
            return;

        _opening = true;
        StartCoroutine(OpenRoutine());
    }

    private IEnumerator OpenRoutine()
    {
        if (lidPivot != null)
        {
            Quaternion openRotation = _closedLidRotation * Quaternion.Euler(105f, 0f, 0f);
            float elapsed = 0f;
            const float duration = 0.28f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                lidPivot.localRotation = Quaternion.Slerp(_closedLidRotation, openRotation, t);
                yield return null;
            }
            lidPivot.localRotation = openRotation;
        }

        _opened = true;
        _opening = false;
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
        Opened?.Invoke();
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

    private void EnsureLidPivot()
    {
        if (lidPivot != null)
            return;

        lidPivot = FindNamedChild(transform, "LidHinge");
        if (lidPivot != null)
            return;

        lidPivot = new GameObject("LidHinge").transform;
        lidPivot.SetParent(transform, false);
        lidPivot.localPosition = new Vector3(0f, 0.58f, 0.36f);

        GameObject lid = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lid.name = "LidProxy";
        lid.transform.SetParent(lidPivot, false);
        lid.transform.localPosition = new Vector3(0f, 0f, -0.36f);
        lid.transform.localScale = new Vector3(0.82f, 0.08f, 0.76f);
        Collider lidCollider = lid.GetComponent<Collider>();
        if (lidCollider != null)
            Destroy(lidCollider);

        Renderer lidRenderer = lid.GetComponent<Renderer>();
        Renderer[] crateRenderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < crateRenderers.Length; i++)
        {
            if (crateRenderers[i] == lidRenderer || crateRenderers[i].sharedMaterial == null)
                continue;
            lidRenderer.sharedMaterial = crateRenderers[i].sharedMaterial;
            break;
        }

        _closedLidRotation = lidPivot.localRotation;
    }

    private static Transform FindNamedChild(Transform root, string childName)
    {
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child.name == childName)
                return child;

            Transform nested = FindNamedChild(child, childName);
            if (nested != null)
                return nested;
        }

        return null;
    }
}
