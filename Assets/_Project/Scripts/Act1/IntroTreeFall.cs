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
    [SerializeField] private PlayerVitals vitals;
    [SerializeField] private DamageVignette vignette;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private ObjectiveManager objectives;

    public UnityEvent onUnbuckled;
    public UnityEvent onLanded;

    private float _savedGravity = -15f;
    private float _savedMoveSpeed = 12f;
    private float _savedSprintSpeed = 18f;
    private bool _buckled = true;
    private bool _landed;
    private float _fallTimer;

    private void Start()
    {
        if (controller != null)
        {
            _savedGravity = controller.Gravity < -0.1f ? controller.Gravity : -15f;
            _savedMoveSpeed = controller.MoveSpeed > 0.1f ? controller.MoveSpeed : 12f;
            _savedSprintSpeed = controller.SprintSpeed > 0.1f ? controller.SprintSpeed : 18f;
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
        if (controller != null && Terrain.activeTerrain != null)
        {
            Vector3 p = controller.transform.position;
            float floorY = Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y;
            if (p.y <= floorY + 0.08f)
            {
                var cc = controller.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                controller.transform.position = new Vector3(p.x, floorY + 0.05f, p.z);
                if (cc != null) cc.enabled = true;
                Land();
                return;
            }
        }

        bool grounded = controller != null && controller.Grounded;
        if (_fallTimer > 0.4f && (grounded || _fallTimer > 2.5f))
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
        _fallTimer = 0f;
        if (controller != null)
            controller.Gravity = _savedGravity < -0.1f ? _savedGravity : -15f;

        ShowPrompt(false);
        if (sfx != null)
            sfx.PlayTreeFall();
        onUnbuckled?.Invoke();
    }

    private void Land()
    {
        _landed = true;

        // The opening fall removes half of the player's current health.
        if (vitals != null)
            vitals.TakeDamage(vitals.Health * 0.5f);

        // Keep the existing no-injury/splint story behavior and interactor flow.
        if (injury != null && injury.IsInjured)
            injury.ForceHeal();

        if (controller != null)
        {
            controller.MoveSpeed = Mathf.Max(_savedMoveSpeed, 12f);
            controller.SprintSpeed = Mathf.Max(_savedSprintSpeed, controller.MoveSpeed * 1.5f);
        }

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
