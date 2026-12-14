using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared, low-cost visual for the single currently active world objective.</summary>
public static class ObjectiveBeam
{
    // Objectives within this distance use the beam; farther objectives use the screen-edge arrow.
    public const float NearDistanceMeters = 600f;
    // Narrow marker column: the cylinder diameter is twice this radius (1.2 m wide).
    public const float BeamRadiusMeters = 0.6f;
    // A tall beam clears ridges, trees and the fog band without becoming a wall of colour.
    public const float BeamHeightMeters = 1500f;
    public const float ArrowSizePixels = 64f;
    public const float ArrowEdgeInsetPixels = 72f;
    // High alpha keeps the objective colour sharp instead of a washed-out haze.
    public static readonly Color ObjectiveBeamColor = new Color(1f, 0.8f, 0.05f, 0.9f);
    public static readonly Color ObjectiveArrowColor = new Color(1f, 0.8f, 0.05f, 1f);
    public static readonly Color DangerBeamColor = new Color(1f, 0.12f, 0.06f, 0.9f);
    public static readonly Color DangerArrowColor = new Color(1f, 0.12f, 0.06f, 1f);

    private static GameObject _beamObject;
    private static Material _material;
    private static ObjectiveArrowIndicator _indicator;
    private static Transform _currentTarget;

    public static Transform CurrentTargetForAudit => _currentTarget;
    public static bool IsVisibleForAudit => _beamObject != null && _beamObject.activeSelf;

    public static void Show(Transform target, Color? tint = null, string label = null)
    {
        if (target == null)
        {
            Clear();
            return;
        }

        EnsureBeam();
        _currentTarget = target;
        _beamObject.transform.SetParent(target, false);
        _beamObject.transform.localPosition = Vector3.up * (BeamHeightMeters * 0.5f);
        _beamObject.transform.localRotation = Quaternion.identity;
        _beamObject.transform.localScale = new Vector3(BeamRadiusMeters * 2f, BeamHeightMeters * 0.5f, BeamRadiusMeters * 2f);
        if (_material != null)
        {
            Color color = tint ?? ObjectiveBeamColor;
            if (_material.HasProperty("_BaseColor")) _material.SetColor("_BaseColor", color);
            if (_material.HasProperty("_Color")) _material.SetColor("_Color", color);
            if (_material.HasProperty("_EmissionColor"))
            {
                // A small emission lift keeps the hue saturated; a large value clips to white.
                _material.SetColor("_EmissionColor", new Color(color.r * 0.35f, color.g * 0.35f, color.b * 0.35f, 1f));
            }
        }

        EnsureIndicator();
        if (_indicator != null)
            _indicator.SetTarget(target, string.IsNullOrEmpty(label) ? target.name : label, _beamObject, tint ?? ObjectiveBeamColor);
    }

    public static void Clear()
    {
        _currentTarget = null;
        if (_beamObject != null)
            _beamObject.SetActive(false);
        if (_indicator != null)
            _indicator.ClearTarget();
    }

    private static void EnsureBeam()
    {
        if (_beamObject != null)
            return;

        if (_material != null)
        {
            Object.Destroy(_material);
            _material = null;
        }

        _beamObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        _beamObject.name = "CurrentObjectiveBeam";
        Collider beamCollider = _beamObject.GetComponent<Collider>();
        if (beamCollider != null)
        {
            beamCollider.enabled = false;
            Object.Destroy(beamCollider);
        }

        Renderer renderer = _beamObject.GetComponent<Renderer>();
        Shader shader = Shader.Find("LastSignal/ObjectiveBeamUnlit")
            ?? Shader.Find("Universal Render Pipeline/Unlit")
            ?? Shader.Find("Unlit/Color");
        if (renderer != null && shader != null)
        {
            _material = new Material(shader);
            Color color = ObjectiveBeamColor;
            if (_material.HasProperty("_BaseColor")) _material.SetColor("_BaseColor", color);
            if (_material.HasProperty("_Color")) _material.SetColor("_Color", color);
            if (_material.HasProperty("_EmissionColor"))
            {
                _material.EnableKeyword("_EMISSION");
                _material.SetColor("_EmissionColor", new Color(color.r * 0.35f, color.g * 0.35f, color.b * 0.35f, 1f));
            }
            if (_material.HasProperty("_Surface")) _material.SetFloat("_Surface", 1f);
            if (_material.HasProperty("_Blend")) _material.SetFloat("_Blend", 0f);
            if (_material.HasProperty("_ZWrite")) _material.SetFloat("_ZWrite", 0f);
            _material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        _beamObject.SetActive(false);
    }

    private static void EnsureIndicator()
    {
        if (_indicator != null)
            return;

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("ObjectiveIndicatorCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
        }

        GameObject indicatorObject = new GameObject("ObjectiveArrowIndicator", typeof(RectTransform));
        indicatorObject.transform.SetParent(canvas.transform, false);
        _indicator = indicatorObject.AddComponent<ObjectiveArrowIndicator>();
        _indicator.Initialize(canvas, Camera.main);
    }
}
