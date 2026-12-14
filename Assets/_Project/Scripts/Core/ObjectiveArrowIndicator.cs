using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Pooled screen-edge objective marker used when its world beam is out of near range.</summary>
public sealed class ObjectiveArrowIndicator : MonoBehaviour
{
    private Canvas _canvas;
    private RectTransform _canvasRect;
    private Camera _camera;
    private Transform _target;
    private GameObject _beam;
    private RectTransform _arrowRect;
    private TMP_Text _arrowText;
    private TMP_Text _titleText;
    private TMP_Text _distanceText;
    private float _nextRefreshTime;
    private bool _initialized;

    public void Initialize(Canvas canvas, Camera cameraToUse)
    {
        if (_initialized)
            return;

        _initialized = true;
        _canvas = canvas;
        _canvasRect = canvas != null ? canvas.GetComponent<RectTransform>() : null;
        _camera = cameraToUse;
        BuildUi();
        gameObject.SetActive(false);
    }

    public void SetTarget(Transform target, string label, GameObject beam, Color? tint = null)
    {
        _target = target;
        _beam = beam;
        if (_camera == null)
            _camera = Camera.main;
        Color color = tint ?? ObjectiveBeam.ObjectiveArrowColor;
        color.a = 1f;
        if (_arrowText != null)
            _arrowText.color = color;
        if (_titleText != null)
            _titleText.text = label ?? string.Empty;
        if (_titleText != null)
            _titleText.color = color;
        if (_distanceText != null)
            _distanceText.color = color;
        _nextRefreshTime = 0f;
        RefreshIndicator();
    }

    public void ClearTarget()
    {
        _target = null;
        _beam = null;
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (Time.unscaledTime < _nextRefreshTime)
            return;

        _nextRefreshTime = Time.unscaledTime + 0.1f;
        RefreshIndicator();
    }

    private void RefreshIndicator()
    {
        if (_target == null || _camera == null || _canvasRect == null)
        {
            if (_beam != null)
                _beam.SetActive(false);
            gameObject.SetActive(false);
            return;
        }

        float distance = Vector3.Distance(_camera.transform.position, _target.position);
        Vector3 projected = _camera.WorldToScreenPoint(_target.position);
        bool offscreen = projected.z <= 0f || projected.x < 0f || projected.x > Screen.width
            || projected.y < 0f || projected.y > Screen.height;
        bool showArrow = distance > ObjectiveBeam.NearDistanceMeters || offscreen;
        if (_beam != null)
            _beam.SetActive(!showArrow);
        gameObject.SetActive(showArrow);
        if (!showArrow)
            return;

        _distanceText.SetText("{0:0} m", distance);
        UpdateArrowPosition();
    }

    private void UpdateArrowPosition()
    {
        Vector3 projected = _camera.WorldToScreenPoint(_target.position);
        Vector2 direction = new Vector2(projected.x - Screen.width * 0.5f, projected.y - Screen.height * 0.5f);
        if (projected.z < 0f)
            direction = -direction;
        if (direction.sqrMagnitude < 0.001f)
            direction = Vector2.up;
        direction.Normalize();

        float inset = ObjectiveBeam.ArrowEdgeInsetPixels;
        float halfWidth = Mathf.Max(1f, Screen.width * 0.5f - inset);
        float halfHeight = Mathf.Max(1f, Screen.height * 0.5f - inset);
        float xScale = Mathf.Abs(direction.x) > 0.001f ? halfWidth / Mathf.Abs(direction.x) : float.PositiveInfinity;
        float yScale = Mathf.Abs(direction.y) > 0.001f ? halfHeight / Mathf.Abs(direction.y) : float.PositiveInfinity;
        Vector2 screenPosition = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) + direction * Mathf.Min(xScale, yScale);

        Camera canvasCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _camera;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPosition, canvasCamera, out Vector2 localPosition))
            _arrowRect.anchoredPosition = localPosition;

        _arrowRect.sizeDelta = Vector2.one * ObjectiveBeam.ArrowSizePixels;
        _arrowRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
    }

    private void BuildUi()
    {
        if (_canvas == null)
            return;

        RectTransform root = GetComponent<RectTransform>();
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;

        GameObject arrowObject = new GameObject("Arrow", typeof(RectTransform), typeof(TextMeshProUGUI));
        arrowObject.transform.SetParent(transform, false);
        _arrowRect = arrowObject.GetComponent<RectTransform>();
        _arrowRect.anchorMin = new Vector2(0.5f, 0.5f);
        _arrowRect.anchorMax = new Vector2(0.5f, 0.5f);
        _arrowRect.pivot = new Vector2(0.5f, 0.5f);
        _arrowText = arrowObject.GetComponent<TextMeshProUGUI>();
        _arrowText.text = "▲";
        _arrowText.fontSize = 48f;
        _arrowText.alignment = TextAlignmentOptions.Center;
        _arrowText.color = ObjectiveBeam.ObjectiveArrowColor;
        _arrowText.raycastTarget = false;

        GameObject titleObject = new GameObject("ObjectiveLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleObject.transform.SetParent(transform, false);
        RectTransform titleRect = titleObject.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -28f);
        titleRect.sizeDelta = new Vector2(800f, 48f);
        _titleText = titleObject.GetComponent<TextMeshProUGUI>();
        _titleText.fontSize = 28f;
        _titleText.alignment = TextAlignmentOptions.Center;
        _titleText.color = ObjectiveBeam.ObjectiveArrowColor;
        _titleText.raycastTarget = false;

        GameObject distanceObject = new GameObject("ObjectiveDistance", typeof(RectTransform), typeof(TextMeshProUGUI));
        distanceObject.transform.SetParent(transform, false);
        RectTransform distanceRect = distanceObject.GetComponent<RectTransform>();
        distanceRect.anchorMin = new Vector2(0.5f, 1f);
        distanceRect.anchorMax = new Vector2(0.5f, 1f);
        distanceRect.pivot = new Vector2(0.5f, 1f);
        distanceRect.anchoredPosition = new Vector2(0f, -68f);
        distanceRect.sizeDelta = new Vector2(300f, 38f);
        _distanceText = distanceObject.GetComponent<TextMeshProUGUI>();
        _distanceText.fontSize = 23f;
        _distanceText.alignment = TextAlignmentOptions.Center;
        _distanceText.color = ObjectiveBeam.ObjectiveArrowColor;
        _distanceText.raycastTarget = false;

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (font == null)
        {
            TMP_Text[] existingTexts = _canvas.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < existingTexts.Length; i++)
            {
                if (existingTexts[i] != null && existingTexts[i] != _arrowText && existingTexts[i] != _titleText && existingTexts[i] != _distanceText)
                {
                    font = existingTexts[i].font;
                    if (font != null)
                        break;
                }
            }
        }

        if (font != null)
        {
            _arrowText.font = font;
            _titleText.font = font;
            _distanceText.font = font;
        }

        ApplyOutline(_arrowText, 0.18f);
        ApplyOutline(_titleText, 0.18f);
        ApplyOutline(_distanceText, 0.18f);
    }

    private static void ApplyOutline(TMP_Text label, float width)
    {
        if (label == null || label.font == null)
            return;
        // TMP throws from set_outlineWidth when the font material is not ready yet.
        if (label.fontMaterial == null)
            return;
        label.outlineWidth = width;
        label.outlineColor = Color.black;
    }
}
