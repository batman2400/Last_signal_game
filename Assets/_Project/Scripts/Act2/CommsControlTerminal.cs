using UnityEngine;
using UnityEngine.Events;

public class CommsControlTerminal : MonoBehaviour, IInteractable
{
    public const string CrashMarkerLabel = "Crash Site — Needed Battery Parts";
    public const string StatusLine = "Comms array damaged — power cells & batteries missing. Crash site coordinates uploaded to Map.";

    [SerializeField] private MapUI map;
    [SerializeField] private string crashMarkerLabel = CrashMarkerLabel;
    [SerializeField] private string subtitle = StatusLine;
    [SerializeField] private Act2FlowManager flow;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private Light sparkLight;
    [SerializeField] private ParticleSystem sparks;
    [SerializeField] public UnityEvent onCommsInspected = new UnityEvent();

    private bool _inspected;
    private float _baseIntensity = 2.2f;

    public bool IsInspected => _inspected;

    private void Start()
    {
        if (sparkLight != null)
            _baseIntensity = sparkLight.intensity;
        if (sparks != null && !sparks.isPlaying)
            sparks.Play(true);
    }

    private void Update()
    {
        if (sparkLight == null)
            return;

        float speed = _inspected ? 18f : 9f;
        float noise = Mathf.PerlinNoise(4.2f, Time.time * speed);
        float dip = noise > 0.72f ? 0.15f : 1f;
        sparkLight.intensity = _baseIntensity * Mathf.Lerp(0.35f, 1.15f, noise) * dip;
    }

    public string GetPromptText()
    {
        return _inspected
            ? "Crash site coordinates uploaded to Map"
            : "Press E to inspect the comms array";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (_inspected)
            return;

        _inspected = true;
        if (map != null)
            map.RevealMarker(string.IsNullOrEmpty(crashMarkerLabel) ? CrashMarkerLabel : crashMarkerLabel);
        if (sparks != null)
        {
            sparks.Play(true);
            sparks.Emit(28);
        }

        if (sfx != null)
            sfx.PlayRadioStatic();
        if (flow != null)
            flow.ShowSubtitle(string.IsNullOrEmpty(subtitle) ? StatusLine : subtitle);

        onCommsInspected?.Invoke();
    }
}
