using UnityEngine;

/// <summary>Shared, low-cost visual for the single currently active world objective.</summary>
public static class ObjectiveBeam
{
    // Shared sizing and rendering parameters for all act flows.
    public const float RadiusMeters = 4f;
    public const float HeightMeters = 150f;
    public static readonly Color CurrentObjectiveColor = new Color(1f, 0.78f, 0.12f, 0.38f);

    private static GameObject _beamObject;
    private static Material _material;
    private static Camera _camera;
    private static float _originalFarClip;
    private const float ObjectiveVisibilityDistance = 5000f;

    public static void Show(Transform target, Color? tint = null)
    {
        if (target == null)
        {
            Clear();
            return;
        }

        EnsureBeam();
        EnsureVisibilityDistance();
        _beamObject.transform.SetParent(target, false);
        _beamObject.transform.localPosition = Vector3.up * (HeightMeters * 0.5f);
        _beamObject.transform.localRotation = Quaternion.identity;
        _beamObject.transform.localScale = new Vector3(RadiusMeters * 2f, HeightMeters * 0.5f, RadiusMeters * 2f);
        if (_material != null)
        {
            Color color = tint ?? CurrentObjectiveColor;
            if (_material.HasProperty("_BaseColor")) _material.SetColor("_BaseColor", color);
            if (_material.HasProperty("_Color")) _material.SetColor("_Color", color);
            if (_material.HasProperty("_EmissionColor")) _material.SetColor("_EmissionColor", color * 1.8f);
        }
        _beamObject.SetActive(true);
    }

    public static void Clear()
    {
        if (_beamObject != null)
            _beamObject.SetActive(false);
        RestoreVisibilityDistance();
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
            Color color = CurrentObjectiveColor;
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
    }

    private static void EnsureVisibilityDistance()
    {
        if (_camera == null)
            _camera = Camera.main;
        if (_camera == null || _camera.farClipPlane >= ObjectiveVisibilityDistance)
            return;

        _originalFarClip = _camera.farClipPlane;
        _camera.farClipPlane = ObjectiveVisibilityDistance;
    }

    private static void RestoreVisibilityDistance()
    {
        if (_camera != null && _originalFarClip > 0f)
            _camera.farClipPlane = _originalFarClip;
        _originalFarClip = 0f;
        _camera = null;
    }
}
