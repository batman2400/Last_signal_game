using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared, low-cost visual for the single currently active world objective.</summary>
public static class ObjectiveBeam
{
    // Objectives within this distance use the beam; farther objectives use the screen-edge arrow.
    // Lower this distance if the longer-range beam becomes expensive on target hardware.
    public const float NearDistanceMeters = 2500f;
    // The cylinder diameter is twice this radius: 0.75 m keeps the beam 1.5 m wide.
    // Lower the radius to reduce fill cost if frame rate drops.
    public const float BeamRadiusMeters = 0.75f;
    // A 1000 m beam helps it clear ridges and trees; lower this if needed for performance.
    public const float BeamHeightMeters = 1000f;
    public const float ArrowSizePixels = 64f;
    public const float ArrowEdgeInsetPixels = 72f;
    public static readonly Color ObjectiveBeamColor = new Color(1f, 0.78f, 0.12f, 0.38f);
    public static readonly Color ObjectiveArrowColor = new Color(1f, 0.78f, 0.12f, 1f);

    private static GameObject _beamObject;
    private static Material _material;
    private static ObjectiveArrowIndicator _indicator;

    public static void Show(Transform target, Color? tint = null, string label = null)
    {
        if (target == null)
        {
            Clear();
            return;
        }

        EnsureBeam();
        _beamObject.transform.SetParent(target, false);
        _beamObject.transform.localPosition = Vector3.up * (BeamHeightMeters * 0.5f);
        _beamObject.transform.localRotation = Quaternion.identity;
        _beamObject.transform.localScale = new Vector3(BeamRadiusMeters * 2f, BeamHeightMeters * 0.5f, BeamRadiusMeters * 2f);
        if (_material != null)
        {
            Color color = tint ?? ObjectiveBeamColor;
            if (_material.HasProperty("_BaseColor")) _material.SetColor("_BaseColor", color);
            if (_material.HasProperty("_Color")) _material.SetColor("_Color", color);
            if (_material.HasProperty("_EmissionColor")) _material.SetColor("_EmissionColor", color * 1.8f);
        }

        EnsureIndicator();
        if (_indicator != null)
            _indicator.SetTarget(target, string.IsNullOrEmpty(label) ? target.name : label, _beamObject);
    }

    public static void Clear()
    {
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
                _material.SetColor("_EmissionColor", color * 1.8f);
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
