using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class IntroTreeFall : MonoBehaviour
{
    [SerializeField] private FirstPersonController controller;
    [SerializeField] private StarterAssetsInputs inputs;
    [SerializeField] private PlayerInteractor interactor;
    [SerializeField] private PlayerInjuryStatus injury;
    [SerializeField] private DamageVignette vignette;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private ObjectiveManager objectives;

    public UnityEvent onUnbuckled;
    public UnityEvent onLanded;

    private float _savedGravity = -15f;
    private bool _buckled = true;
    private bool _falling;
    private bool _landed;
    private float _fallTimer;

    private void Start()
    {
        if (controller != null)
        {
            _savedGravity = controller.Gravity;
            controller.Gravity = 0f;
            controller.MoveSpeed = 0f;
            controller.SprintSpeed = 0f;
        }

        if (interactor != null)
            interactor.enabled = false;

        if (objectives != null)
        {
            objectives.SetAll(
                "Objective: Press E to unbuckle the seat",
                "Status: Strapped into the seat",
                "Look down at the clearing");
        }

        ShowPrompt(true);
    }

    private void Update()
    {
        if (_landed)
            return;

        if (_buckled)
        {
            if (!Act1FlowManager.BlocksGameplay
                && Keyboard.current != null
                && Keyboard.current.eKey.wasPressedThisFrame)
            {
                Unbuckle();
            }

            return;
        }

        _fallTimer += Time.deltaTime;
        bool grounded = controller != null && controller.Grounded;
        if (_fallTimer > 0.4f && grounded)
            Land();
    }

    private void LateUpdate()
    {
        if (_landed || controller == null)
            return;

        controller.MoveSpeed = 0f;
        controller.SprintSpeed = 0f;
        if (_buckled)
            controller.Gravity = 0f;

        if (inputs != null)
        {
            inputs.move = Vector2.zero;
            inputs.jump = false;
            inputs.sprint = false;
        }
    }

    private void Unbuckle()
    {
        _buckled = false;
        _falling = true;
        _fallTimer = 0f;
        if (controller != null)
            controller.Gravity = _savedGravity;

        ShowPrompt(false);
        if (sfx != null)
            sfx.PlayTreeFall();
        onUnbuckled?.Invoke();
    }

    private void Land()
    {
        _falling = false;
        _landed = true;

        if (injury != null)
            injury.ApplyBrokenArm();
        if (vignette != null)
            vignette.Pulse();
        if (sfx != null)
            sfx.PlayPain();
        if (interactor != null)
            interactor.enabled = true;

        ShowPrompt(false);
        onLanded?.Invoke();
    }

    private void ShowPrompt(bool visible)
    {
        if (promptText == null)
            return;

        promptText.enabled = visible;
        promptText.text = visible ? "Press E to unbuckle seat" : string.Empty;
    }
}
