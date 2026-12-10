using StarterAssets;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Speed-sensitive hazard pit. Lethality depends on how fast the player is moving when
/// they trigger it: sprinting = lethal (act reload), walking = broken arm (needs a splint).
/// Self-contained: finds the player systems at runtime, no scene references needed, and
/// does not touch VietnameseTrap or any team script.
/// </summary>
[RequireComponent(typeof(Collider))]
public class SpeedTrap : MonoBehaviour
{
    [Header("Rule")]
    [Tooltip("Tutorial trap: never lethal, only injures (use for the first trap in Act 1).")]
    [SerializeField] private bool alwaysNonLethal = false;
    [Tooltip("Pick the lethal speed automatically: halfway between the controller's walk and sprint speed.")]
    [SerializeField] private bool autoThreshold = true;
    [Tooltip("Horizontal speed (m/s) at or above which the trap is lethal. Used when Auto Threshold is off.")]
    [SerializeField] private float manualSprintThreshold = 5f;

    [Header("Non-lethal result")]
    [SerializeField] private float injuryHealthDamage = 15f;
    [SerializeField] private float injuryStaminaDamage = 10f;
    [SerializeField] private string hintMessage = "Running here would have killed you.";
    [SerializeField] private float hintSeconds = 6f;

    [Header("Lethal result")]
    [SerializeField] private string lethalMessage = "You sprinted into a pit trap!";

    [Header("Telegraph (fairness)")]
    [Tooltip("Hides the pit under this leaf layer; it is removed when the trap fires.")]
    [SerializeField] private GameObject leafCover;
    [Tooltip("A stake mesh that is cloned so the tips poke through the leaves.")]
    [SerializeField] private Transform stakeTemplate;
    [SerializeField] private int peekingStakes = 6;
    [Tooltip("How far a stake tip pokes above the leaf layer, in metres.")]
    [SerializeField] private float stakePeekHeight = 0.12f;
    [SerializeField] private float stakeScatterRadius = 0.75f;
    [Tooltip("Top surface height of the leaf layer in local space (LeafCover y + half its thickness).")]
    [SerializeField] private float leafTopLocalY = 0.08f;

    [Header("SFX hooks")]
    [SerializeField] private AudioClip triggerClip;
    [SerializeField, Range(0f, 1f)] private float triggerVolume = 0.8f;

    [Header("Events")]
    public UnityEvent onTriggered;
    public UnityEvent onInjured;
    public UnityEvent onLethal;

    public bool Fired { get; private set; }

    private float _hintUntil;
    private GUIStyle _hintStyle;

    private void Awake()
    {
        // Auto-wire from the PF_TrapPit1 child names if the references were not assigned.
        if (leafCover == null)
        {
            var leaf = transform.Find("LeafCover");
            if (leaf != null) leafCover = leaf.gameObject;
        }
        if (stakeTemplate == null)
            stakeTemplate = transform.Find("Spikes");

        SpawnPeekingStakes();
    }

    private void Reset()
    {
        var c = GetComponent<Collider>();
        if (c != null)
            c.isTrigger = true;
    }

    /// <summary>Clones the template stake a few times so tips poke through the leaf cover.</summary>
    private void SpawnPeekingStakes()
    {
        if (stakeTemplate == null || peekingStakes <= 0)
            return;

        var rng = new System.Random(Mathf.RoundToInt(transform.position.x * 73f + transform.position.z * 131f));
        float halfHeight = stakeTemplate.localScale.y * 0.5f;
        for (int i = 0; i < peekingStakes; i++)
        {
            var clone = Instantiate(stakeTemplate.gameObject, transform);
            clone.name = "PeekingStake_" + i;

            float angle = (float)(rng.NextDouble() * Mathf.PI * 2f);
            float radius = Mathf.Sqrt((float)rng.NextDouble()) * stakeScatterRadius;
            float tilt = ((float)rng.NextDouble() - 0.5f) * 24f;
            var pos = new Vector3(Mathf.Cos(angle) * radius, leafTopLocalY + stakePeekHeight - halfHeight, Mathf.Sin(angle) * radius);
            clone.transform.localPosition = pos;
            clone.transform.localRotation = Quaternion.Euler(tilt, (float)(rng.NextDouble() * 360f), tilt * 0.5f);

            var col = clone.GetComponent<Collider>();
            if (col != null)
                Destroy(col);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Fired || other == null)
            return;

        var fpc = other.GetComponentInParent<FirstPersonController>();
        if (fpc == null)
            return;

        Fired = true;

        float speed = 0f;
        var cc = fpc.GetComponent<CharacterController>();
        if (cc != null)
        {
            var v = cc.velocity;
            v.y = 0f;
            speed = v.magnitude;
        }

        bool lethal = !alwaysNonLethal && IsLethalSpeed(fpc, speed);

        if (leafCover != null)
            leafCover.SetActive(false);

        if (triggerClip != null)
            AudioSource.PlayClipAtPoint(triggerClip, transform.position, triggerVolume);

        onTriggered?.Invoke();

        if (lethal)
            Kill(fpc);
        else
            Injure();

        // One-shot: stop the same pit from firing again.
        var trigger = GetComponent<Collider>();
        if (trigger != null)
            trigger.enabled = false;
    }

    private bool IsLethalSpeed(FirstPersonController fpc, float speed)
    {
        // If the player cannot sprint right now (e.g. broken arm), the trap can never kill.
        if (fpc.SprintSpeed <= fpc.MoveSpeed + 0.1f)
            return false;

        float threshold = autoThreshold
            ? Mathf.Lerp(fpc.MoveSpeed, fpc.SprintSpeed, 0.5f)
            : manualSprintThreshold;
        return speed >= threshold;
    }

    private void Kill(FirstPersonController fpc)
    {
        onLethal?.Invoke();

        var flow = Act1FlowManager.Instance;
        if (flow != null)
        {
            flow.FailAndReload(lethalMessage, true);
            return;
        }

        // Outside Act 1: no Act 1 flow manager, fall back to the shared vitals / act restart.
        fpc.enabled = false;
        var vitals = FindAnyObjectByType<PlayerVitals>();
        if (vitals != null)
        {
            vitals.ApplyDamage(999f, 0f);
        }
        else if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.RestartCurrentAct();
        }
    }

    private void Injure()
    {
        onInjured?.Invoke();

        var injury = FindAnyObjectByType<PlayerInjuryStatus>();
        if (injury != null)
            injury.ApplyBrokenArm();

        var vitals = FindAnyObjectByType<PlayerVitals>();
        if (vitals != null)
            vitals.ApplyDamage(injuryHealthDamage, injuryStaminaDamage);

        var vignette = FindAnyObjectByType<DamageVignette>();
        if (vignette != null)
            vignette.Pulse();

        var sfx = FindAnyObjectByType<SimpleSfxPlayer>();
        if (sfx != null)
            sfx.PlayPain();

        if (!string.IsNullOrEmpty(hintMessage))
        {
            _hintUntil = Time.unscaledTime + hintSeconds;
            Debug.Log("[SpeedTrap] " + hintMessage, this);
        }
    }

    // Tiny self-contained hint label so no scene UI wiring is needed.
    private void OnGUI()
    {
        if (Time.unscaledTime >= _hintUntil || string.IsNullOrEmpty(hintMessage))
            return;

        if (_hintStyle == null)
        {
            _hintStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 26,
                fontStyle = FontStyle.Bold
            };
            _hintStyle.normal.textColor = new Color(1f, 0.85f, 0.4f);
        }

        var rect = new Rect(0f, Screen.height * 0.18f, Screen.width, 60f);
        var shadow = new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height);
        var oldColor = GUI.color;
        GUI.color = Color.black;
        GUI.Label(shadow, hintMessage, _hintStyle);
        GUI.color = oldColor;
        GUI.Label(rect, hintMessage, _hintStyle);
    }
}


