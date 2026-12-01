using StarterAssets;
using UnityEngine;
using UnityEngine.Events;

public class UniversityEntrance : MonoBehaviour, IInteractable
{
    [SerializeField] private Collider doorBlocker;
    [SerializeField] private Collider approachTrigger;
    [SerializeField] private Transform leftHinge;
    [SerializeField] private Transform rightHinge;
    [SerializeField] public UnityEvent onLockedAttempt = new UnityEvent();
    [SerializeField] public UnityEvent onDoorUnlocked = new UnityEvent();

    private bool _unlocked;
    private bool _approachFired;
    private bool _opening;
    private float _open;

    public bool IsUnlocked => _unlocked;

    public string GetPromptText()
    {
        if (_unlocked)
            return _opening ? "Door is opening" : "University entrance open";
        return "Door locked — Restore University power first";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (_unlocked)
            return;

        onLockedAttempt?.Invoke();
    }

    public void Unlock()
    {
        if (_unlocked)
            return;

        _unlocked = true;
        _opening = true;
        if (doorBlocker != null)
            doorBlocker.enabled = false;
        if (approachTrigger != null)
            approachTrigger.enabled = false;

        onDoorUnlocked?.Invoke();
    }

    private void Update()
    {
        if (!_opening)
            return;

        _open = Mathf.MoveTowards(_open, 1f, Time.deltaTime / 0.85f);
        if (leftHinge != null)
            leftHinge.localRotation = Quaternion.Euler(0f, Mathf.Lerp(0f, -95f, _open), 0f);
        if (rightHinge != null)
            rightHinge.localRotation = Quaternion.Euler(0f, Mathf.Lerp(0f, 95f, _open), 0f);

        if (_open >= 1f)
        {
            _opening = false;
            enabled = false;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_unlocked || _approachFired || other == null)
            return;
        if (other.GetComponentInParent<FirstPersonController>() == null)
            return;

        _approachFired = true;
        onLockedAttempt?.Invoke();
    }
}
