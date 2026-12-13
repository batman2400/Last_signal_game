using UnityEngine;
using UnityEngine.InputSystem;

public sealed class UIInputStateDriver : MonoBehaviour
{
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;
        if (keyboard.escapeKey.wasPressedThisFrame)
            UIInputState.HandleEscape();
        else if (keyboard.pKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
            UIInputState.HandleResumeKey();
    }
}
