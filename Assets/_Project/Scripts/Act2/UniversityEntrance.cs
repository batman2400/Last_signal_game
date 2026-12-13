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
            return _opening ? "Door is opening" : _open >= 1f ? "University entrance open" : "Press E to open the University entrance";
        return "Door locked: building has no power";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (_unlocked)
        {
            OpenDoor();
            return;
        }

        onLockedAttempt?.Invoke();
    }

    public void Unlock()
    {
        if (_unlocked)
            return;

        _unlocked = true;
        onDoorUnlocked?.Invoke();
    }

    private void OpenDoor()
    {
        if (!_unlocked || _opening || _open >= 1f)
            return;

        _opening = true;
        if (doorBlocker != null)
            doorBlocker.enabled = false;
        if (approachTrigger != null)
            approachTrigger.enabled = false;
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
        if (other == null)
            return;
        if (other.GetComponentInParent<FirstPersonController>() == null)
            return;

        if (_unlocked)
        {
            OpenDoor();
            return;
        }

        if (_approachFired)
            return;
        _approachFired = true;
        onLockedAttempt?.Invoke();
    }

    private void OnTriggerStay(Collider other)
    {
        if (_unlocked && other != null && other.GetComponentInParent<FirstPersonController>() != null)
            OpenDoor();
    }
}
