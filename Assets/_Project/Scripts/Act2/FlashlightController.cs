using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class FlashlightController : MonoBehaviour
{
    [SerializeField] private Transform follow;
    [SerializeField] private Light spotlight;
    [SerializeField] private bool startOn = true;
    [SerializeField] private UnityEvent onToggled = new UnityEvent();

    private void Start()
    {
        if (spotlight != null)
            spotlight.enabled = startOn;
        SnapToCamera();
    }

    private void LateUpdate()
    {
        SnapToCamera();
    }

    private void SnapToCamera()
    {
        if (follow == null)
            return;

        transform.SetPositionAndRotation(
            follow.position + follow.forward * 0.16f - follow.up * 0.05f,
            follow.rotation);
    }

    private void Update()
    {
        if (spotlight == null || Time.timeScale <= 0f)
            return;
        if (Act2FlowManager.BlocksGameplay
            || Act2FlowManager.MapIsOpen
            || Act3FlowManager.BlocksGameplay
            || Act3FlowManager.MapIsOpen
            || Act4FlowManager.BlocksGameplay
            || Act4FlowManager.MapIsOpen)
            return;

        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;
        if (!keyboard.fKey.wasPressedThisFrame && !keyboard.lKey.wasPressedThisFrame)
            return;

        spotlight.enabled = !spotlight.enabled;
        onToggled?.Invoke();
    }
}
