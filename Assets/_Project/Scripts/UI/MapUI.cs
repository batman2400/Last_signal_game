using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MapUI : MonoBehaviour
{
    public enum MarkerKind
    {
        Place,
        Danger
    }

    [Serializable]
    public class MapMarker
    {
        public string label;
        public Transform worldTarget;
        public Color color = Color.white;
        public bool startHidden;
        public MarkerKind kind;
        public bool known;
    }

    private sealed class MarkerVisual
    {
        public RectTransform root;
        public RectTransform fillRect;
        public MapSymbolGraphic outline;
        public MapSymbolGraphic fill;
        public GameObject labelBackground;
        public RectTransform labelRect;
        public TMP_Text label;
        public string displayLabel;
        public Vector2 mapPosition;
    }

    [Header("Map content")]
    [SerializeField] private GameObject panel;
    [SerializeField] private RectTransform mapArea;
    [SerializeField] private Texture2D islandMap;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private Transform player;
    [SerializeField] private Transform headingCamera;
    [SerializeField] private MapConfig mapConfig;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private string mapItemName = "Map";
    [SerializeField] private Vector2 worldMin;
    [SerializeField] private Vector2 worldMax = new Vector2(220f, 220f);
    [SerializeField] private MapMarker[] markers;

    [Header("Map controls")]
    [SerializeField, Min(1f)] private float defaultVisibleWidthMeters = 600f;
    [SerializeField, Min(0.1f)] private float metersPerWorldUnit = 1f;
    [SerializeField, Min(1f)] private float maximumZoom = 8f;
    [SerializeField, Min(4)] private int markerPoolSize = 32;
    [SerializeField] private bool showCornerMap = true;
    [SerializeField, Min(120f)] private float cornerMapSize = 210f;

    public UnityEvent onMapRead;

    private readonly List<MapMarker> _registeredMarkers = new List<MapMarker>(32);
    private RectTransform _mapContent;
    private RawImage _mapImage;
    private Material _runtimeMapMaterial;
    private Texture2D _runtimeFallbackMap;
    private RectTransform _playerRoot;
    private RectTransform _playerOutlineRect;
    private MapSymbolGraphic _playerOutline;
    private MapSymbolGraphic _playerArrow;
    private RectTransform _objectiveRoot;
    private RectTransform _objectiveRingRect;
    private MapSymbolGraphic _objectiveRing;
    private MapSymbolGraphic _objectiveDiamond;
    private readonly RectTransform[] _routeDashes = new RectTransform[32];
    private MarkerVisual[] _markerPool;
    private Button _wholeIslandButton;
    private TMP_Text _wholeIslandButtonLabel;
    private TMP_Text _scaleLabel;
    private RectTransform _scaleBar;
    private TMP_Text _objectiveLabel;
    private RectTransform _compassRoot;
    private MapCompassStarGraphic _compassStar;
    private TMP_Text _compassHeadingLabel;
    private RectTransform _cornerMapRoot;
    private RectTransform _cornerMapViewport;
    private RectTransform _cornerPlayerDot;
    private int _headingSector = -1;
    private float _mapRotationDegrees;
    private Transform _objectiveTarget;
    private Vector3 _objectivePosition;
    private string _objectiveName = "NEXT";
    private bool _objectiveIsSet;
    private bool _unlocked;
    private bool _read;
    private bool _built;
    private bool _wholeIsland;
    private bool _cornerMapOpen;
    private float _zoom = 1f;
    private float _nextMarkerUpdate;
    private float _nextCornerMapUpdate;
    private float _pulseTime;
    private Vector2 _lastViewportSize;
    private float _lastScaleZoom = -1f;

    public bool IsOpen => panel != null && panel.activeSelf;

    private void Awake()
    {
        if (player == null)
        {
            CharacterController controller = FindAnyObjectByType<CharacterController>();
            if (controller != null)
                player = controller.transform;
        }

        if (headingCamera == null)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera != null) headingCamera = mainCamera.transform;
            else if (player != null) headingCamera = player;
        }

        BuildMap();
    }

    private void OnDestroy()
    {
        if (_runtimeMapMaterial != null)
            Destroy(_runtimeMapMaterial);
        if (_runtimeFallbackMap != null)
            Destroy(_runtimeFallbackMap);
    }

    public void EnableMap()
    {
        _unlocked = true;
    }

    public void RevealMarker(string label)
    {
        if (string.IsNullOrEmpty(label))
            return;

        for (int i = 0; i < _registeredMarkers.Count; i++)
        {
            MapMarker marker = _registeredMarkers[i];
            if (string.Equals(marker.label, label, StringComparison.OrdinalIgnoreCase))
            {
                marker.known = true;
                marker.startHidden = false;
            }
        }
    }

    public void RegisterMarker(string label, Transform target, MarkerKind kind, bool known)
    {
        if (string.IsNullOrWhiteSpace(label) || target == null)
            return;

        for (int i = 0; i < _registeredMarkers.Count; i++)
        {
            MapMarker existing = _registeredMarkers[i];
            if (string.Equals(existing.label, label, StringComparison.OrdinalIgnoreCase))
            {
                existing.worldTarget = target;
                existing.kind = kind;
                existing.known = known;
                existing.startHidden = false;
                return;
            }
        }

        var marker = new MapMarker
        {
            label = label,
            worldTarget = target,
            kind = kind,
            known = known
        };
        _registeredMarkers.Add(marker);
        if (_built && _registeredMarkers.Count > _markerPool.Length)
            Array.Resize(ref _markerPool, _registeredMarkers.Count);
        if (_built && _markerPool[_registeredMarkers.Count - 1] == null)
            _markerPool[_registeredMarkers.Count - 1] = CreateMarkerVisual(_registeredMarkers.Count - 1);
        if (_built)
            _markerPool[_registeredMarkers.Count - 1].displayLabel = ShortenLabel(label);
    }

    public void SetMapObjective(Transform target, string label)
    {
        _objectiveTarget = target;
        if (target != null)
            _objectivePosition = target.position;
        SetObjectiveLabel(label);
        _objectiveIsSet = target != null;
        SetActive(_objectiveRoot, _objectiveIsSet);
        SetActive(_objectiveLabel != null ? _objectiveLabel.gameObject : null, _objectiveIsSet);
        SetActiveDashes(_objectiveIsSet);
    }

    public void SetMapObjective(Vector3 position, string label)
    {
        _objectiveTarget = null;
        _objectivePosition = position;
        SetObjectiveLabel(label);
        _objectiveIsSet = true;
        SetActive(_objectiveRoot, true);
        SetActive(_objectiveLabel != null ? _objectiveLabel.gameObject : null, true);
        SetActiveDashes(true);
    }

    public void ClearMapObjective()
    {
        _objectiveTarget = null;
        _objectiveIsSet = false;
        SetActive(_objectiveRoot, false);
        SetActive(_objectiveLabel != null ? _objectiveLabel.gameObject : null, false);
        SetActiveDashes(false);
    }

    public void BringToFront()
    {
        if (panel != null)
            panel.transform.SetAsLastSibling();
    }

    private bool HasMapAccess()
    {
        return _unlocked || (inventory != null && inventory.GetCount(mapItemName) > 0);
    }

    public void ToggleCornerMap()
    {
        if (!HasMapAccess())
            return;

        _cornerMapOpen = !_cornerMapOpen;
        if (_cornerMapOpen && sfx != null)
            sfx.PlayPage();

        UpdateCornerMap();

        if (_cornerMapOpen && !_read)
        {
            _read = true;
            onMapRead?.Invoke();
        }
    }

    public void Open()
    {
        if (!HasMapAccess())
            return;

        if (panel != null)
        {
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
        }

        if (sfx != null)
            sfx.PlayPage();

        UIInputState.Push(this, Close);
        _nextMarkerUpdate = 0f;
        UpdateMapView();
        UpdateCornerMap();

        if (_read)
            return;

        _read = true;
        onMapRead?.Invoke();
    }

    public void Close()
    {
        if (panel != null)
            panel.SetActive(false);

        UIInputState.Pop(this);
    }

    private void OnDisable()
    {
        UIInputState.Pop(this);
    }

    public void ToggleWholeIsland()
    {
        _wholeIsland = !_wholeIsland;
        _zoom = _wholeIsland ? 1f : GetDefaultZoom();
        UpdateWholeIslandButton();
        UpdateScaleBar(true);
        UpdateMapView();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.mKey.wasPressedThisFrame && !MapInputBlocked())
        {
            if (IsOpen)
                Close();
            else
                ToggleCornerMap();
        }

        if (_cornerMapOpen || Time.unscaledTime >= _nextCornerMapUpdate)
        {
            _nextCornerMapUpdate = Time.unscaledTime + 0.1f;
            UpdateCornerMap();
        }

        if (!IsOpen)
            return;

        if (keyboard != null)
        {
            if (keyboard.tabKey.wasPressedThisFrame)
                ToggleWholeIsland();
            if (keyboard.equalsKey.wasPressedThisFrame || keyboard.numpadPlusKey.wasPressedThisFrame)
                ZoomBy(1.15f);
            if (keyboard.minusKey.wasPressedThisFrame || keyboard.numpadMinusKey.wasPressedThisFrame)
                ZoomBy(1f / 1.15f);
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel > 0.01f)
                ZoomBy(1.12f);
            else if (wheel < -0.01f)
                ZoomBy(1f / 1.12f);
        }

        _pulseTime += Time.unscaledDeltaTime;
        UpdatePulse();
        if (Time.unscaledTime >= _nextMarkerUpdate)
        {
            _nextMarkerUpdate = Time.unscaledTime + 0.1f;
            UpdateMapView();
        }
    }

    private static bool MapInputBlocked()
    {
        return Act1FlowManager.BlocksGameplay
            || Act1FlowManager.IsReading
            || Act2FlowManager.BlocksGameplay
            || Act2IslandFlowManager.BlocksGameplay
            || Act3FlowManager.BlocksMap
            || Act4FlowManager.BlocksMap;
    }

    private void BuildMap()
    {
        if (_built || mapArea == null)
            return;

        _built = true;
        BuildViewport();
        BuildMapFrame();
        BuildCornerMap();
        BuildRouteDashes();
        BuildPlayerSymbol();
        BuildObjectiveSymbol();
        BuildMarkerPool();
        RegisterSerializedMarkers();
        if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentAct >= 5)
            RevealMarker("Rawlins");
        _zoom = GetDefaultZoom();
        UpdateWholeIslandButton();
        UpdateScaleBar(true);
        UpdateMapView();
    }

    private void BuildCornerMap()
    {
        if (!showCornerMap || mapArea == null)
            return;

        Transform uiRoot = panel != null && panel.transform.parent != null
            ? panel.transform.parent
            : mapArea.parent;
        var rootObject = new GameObject("CornerIslandMap", typeof(RectTransform), typeof(Image), typeof(Outline));
        rootObject.transform.SetParent(uiRoot, false);
        _cornerMapRoot = rootObject.GetComponent<RectTransform>();
        _cornerMapRoot.anchorMin = _cornerMapRoot.anchorMax = new Vector2(1f, 1f);
        _cornerMapRoot.pivot = new Vector2(1f, 1f);
        _cornerMapRoot.anchoredPosition = new Vector2(-24f, -24f);
        _cornerMapRoot.sizeDelta = new Vector2(cornerMapSize, cornerMapSize);
        Image frame = rootObject.GetComponent<Image>();
        frame.color = new Color(0.81f, 0.72f, 0.53f, 0.96f);
        frame.raycastTarget = false;
        Outline outline = rootObject.GetComponent<Outline>();
        outline.effectColor = new Color(0.2f, 0.13f, 0.07f, 0.98f);
        outline.effectDistance = new Vector2(3f, -3f);

        var viewportObject = new GameObject("CornerMapViewport", typeof(RectTransform), typeof(RectMask2D));
        viewportObject.transform.SetParent(_cornerMapRoot, false);
        _cornerMapViewport = viewportObject.GetComponent<RectTransform>();
        _cornerMapViewport.anchorMin = Vector2.zero;
        _cornerMapViewport.anchorMax = Vector2.one;
        _cornerMapViewport.offsetMin = new Vector2(7f, 7f);
        _cornerMapViewport.offsetMax = new Vector2(-7f, -7f);

        var imageObject = new GameObject("CornerMapTexture", typeof(RectTransform), typeof(RawImage));
        imageObject.transform.SetParent(_cornerMapViewport, false);
        RectTransform imageRect = imageObject.GetComponent<RectTransform>();
        imageRect.anchorMin = Vector2.zero;
        imageRect.anchorMax = Vector2.one;
        imageRect.offsetMin = imageRect.offsetMax = Vector2.zero;
        RawImage image = imageObject.GetComponent<RawImage>();
        image.texture = islandMap;
        image.material = _runtimeMapMaterial;
        image.raycastTarget = false;

        var dotObject = new GameObject("PlayerPositionOutline", typeof(RectTransform));
        dotObject.transform.SetParent(_cornerMapViewport, false);
        _cornerPlayerDot = dotObject.GetComponent<RectTransform>();
        _cornerPlayerDot.anchorMin = _cornerPlayerDot.anchorMax = new Vector2(0.5f, 0.5f);
        _cornerPlayerDot.pivot = new Vector2(0.5f, 0.5f);
        _cornerPlayerDot.sizeDelta = new Vector2(18f, 18f);
        MapSymbolGraphic dotOutline = dotObject.AddComponent<MapSymbolGraphic>();
        dotOutline.SetShape(MapSymbolShape.Circle);
        dotOutline.color = Color.white;
        dotOutline.raycastTarget = false;

        var dotFillObject = new GameObject("BluePlayerDot", typeof(RectTransform));
        dotFillObject.transform.SetParent(_cornerPlayerDot, false);
        RectTransform dotFillRect = dotFillObject.GetComponent<RectTransform>();
        dotFillRect.anchorMin = dotFillRect.anchorMax = new Vector2(0.5f, 0.5f);
        dotFillRect.pivot = new Vector2(0.5f, 0.5f);
        dotFillRect.sizeDelta = new Vector2(12f, 12f);
        MapSymbolGraphic dotFill = dotFillObject.AddComponent<MapSymbolGraphic>();
        dotFill.SetShape(MapSymbolShape.Circle);
        dotFill.color = new Color(0.08f, 0.4f, 0.9f, 1f);
        dotFill.raycastTarget = false;
        rootObject.SetActive(false);
    }

    private void UpdateCornerMap()
    {
        if (_cornerMapRoot == null)
            return;

        if (player == null)
        {
            CharacterController controller = FindAnyObjectByType<CharacterController>();
            if (controller != null)
                player = controller.transform;
        }

        bool visible = _cornerMapOpen && HasMapAccess() && player != null && !IsOpen && !MapInputBlocked();
        SetActive(_cornerMapRoot.gameObject, visible);
        if (!visible || _cornerMapViewport == null || _cornerPlayerDot == null)
            return;

        float width = Mathf.Max(0.001f, worldMax.x - worldMin.x);
        float depth = Mathf.Max(0.001f, worldMax.y - worldMin.y);
        float nx = Mathf.Clamp01((player.position.x - worldMin.x) / width);
        float nz = Mathf.Clamp01((player.position.z - worldMin.y) / depth);
        Vector2 size = _cornerMapViewport.rect.size;
        if (size.x <= 0f || size.y <= 0f)
            size = _cornerMapRoot.sizeDelta - Vector2.one * 14f;
        _cornerPlayerDot.anchoredPosition = new Vector2((nx - 0.5f) * size.x, (nz - 0.5f) * size.y);
    }

    private void BuildViewport()
    {
        if (mapArea.GetComponent<RectMask2D>() == null)
            mapArea.gameObject.AddComponent<RectMask2D>();
        Image areaImage = mapArea.GetComponent<Image>();
        if (areaImage != null)
            areaImage.color = new Color(0.82f, 0.73f, 0.56f, 1f);

        var contentObject = new GameObject("MapContent", typeof(RectTransform));
        contentObject.transform.SetParent(mapArea, false);
        contentObject.transform.SetAsFirstSibling();
        _mapContent = contentObject.GetComponent<RectTransform>();
        _mapContent.anchorMin = _mapContent.anchorMax = new Vector2(0.5f, 0.5f);
        _mapContent.pivot = new Vector2(0.5f, 0.5f);
        _mapContent.sizeDelta = mapArea.rect.size;

        if (islandMap == null)
            islandMap = Resources.Load<Texture2D>("IslandMap");
        if (islandMap == null)
            islandMap = CreateFallbackMap();

        var imageObject = new GameObject("ParchmentMap", typeof(RectTransform), typeof(RawImage));
        imageObject.transform.SetParent(_mapContent, false);
        var imageRect = imageObject.GetComponent<RectTransform>();
        imageRect.anchorMin = Vector2.zero;
        imageRect.anchorMax = Vector2.one;
        imageRect.offsetMin = Vector2.zero;
        imageRect.offsetMax = Vector2.zero;
        _mapImage = imageObject.GetComponent<RawImage>();
        _mapImage.texture = islandMap;
        _mapImage.raycastTarget = false;
        Shader parchmentShader = Shader.Find("UI/MapParchment");
        if (parchmentShader != null)
        {
            _runtimeMapMaterial = new Material(parchmentShader);
            _mapImage.material = _runtimeMapMaterial;
        }

        var outline = mapArea.GetComponent<Outline>();
        if (outline == null)
            outline = mapArea.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.25f, 0.18f, 0.1f, 0.95f);
        outline.effectDistance = new Vector2(4f, -4f);

        Vector2 rectSize = mapArea.rect.size;
        if (rectSize.x <= 0f || rectSize.y <= 0f)
            rectSize = new Vector2(760f, 760f);
        _mapContent.sizeDelta = rectSize;
        _lastViewportSize = rectSize;
    }

    private void BuildMapFrame()
    {
        TMP_Text title = panel != null ? panel.transform.Find("MapTitle")?.GetComponent<TMP_Text>() : null;
        if (title != null)
            title.text = "ISLAND FIELD MAP";

        BuildCompassRose();

        _scaleBar = CreateRect("ScaleBar", mapArea, new Vector2(0.06f, 0.055f), new Vector2(0f, 0f), new Vector2(120f, 4f));
        Image scaleImage = _scaleBar.gameObject.AddComponent<Image>();
        scaleImage.color = new Color(0.24f, 0.18f, 0.12f, 0.95f);
        scaleImage.raycastTarget = false;
        _scaleLabel = CreateText("ScaleLabel", mapArea, "100 m", 14f, new Color(0.25f, 0.19f, 0.12f), TextAlignmentOptions.Left);
        _scaleLabel.rectTransform.anchorMin = _scaleLabel.rectTransform.anchorMax = new Vector2(0.06f, 0.055f);
        _scaleLabel.rectTransform.pivot = new Vector2(0f, 0f);
        _scaleLabel.rectTransform.anchoredPosition = new Vector2(0f, 8f);
        _scaleLabel.rectTransform.sizeDelta = new Vector2(130f, 22f);

        var legend = CreateText("MapLegend", panel != null ? panel.transform : mapArea,
            "<color=#397bb4>▲</color> YOU     <color=#d5a52d>◆</color> NEXT     <color=#b53b32>◆</color> DANGER",
            17f, new Color(0.26f, 0.2f, 0.13f), TextAlignmentOptions.Center);
        legend.richText = true;
        legend.rectTransform.anchorMin = legend.rectTransform.anchorMax = new Vector2(0.5f, 0.055f);
        legend.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        legend.rectTransform.anchoredPosition = new Vector2(0f, 4f);
        legend.rectTransform.sizeDelta = new Vector2(580f, 34f);

        var buttonObject = new GameObject("WholeIslandButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(mapArea, false);
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.92f, 0.055f);
        buttonRect.pivot = new Vector2(1f, 0f);
        buttonRect.anchoredPosition = Vector2.zero;
        buttonRect.sizeDelta = new Vector2(150f, 34f);
        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(0.30f, 0.23f, 0.15f, 0.92f);
        _wholeIslandButton = buttonObject.GetComponent<Button>();
        _wholeIslandButton.targetGraphic = buttonImage;
        _wholeIslandButton.onClick.AddListener(ToggleWholeIsland);
        _wholeIslandButtonLabel = CreateText("Text", buttonObject.transform, "WHOLE ISLAND", 13f, Color.white, TextAlignmentOptions.Center);
        Stretch(_wholeIslandButtonLabel.rectTransform, 4f);

        _objectiveLabel = CreateText("NextObjectiveLabel", mapArea, "", 14f, new Color(0.40f, 0.29f, 0.08f), TextAlignmentOptions.Center);
        _objectiveLabel.fontStyle = FontStyles.Bold;
        _objectiveLabel.rectTransform.anchorMin = _objectiveLabel.rectTransform.anchorMax = new Vector2(0.5f, 0.96f);
        _objectiveLabel.rectTransform.anchoredPosition = new Vector2(0f, -4f);
        _objectiveLabel.rectTransform.sizeDelta = new Vector2(280f, 24f);
        _objectiveLabel.gameObject.SetActive(false);
    }

    private void BuildCompassRose()
    {
        _compassRoot = CreateRect("CompassRose", mapArea, new Vector2(0.91f, 0.88f), Vector2.zero, Vector2.one * 96f);
        float side = Mathf.Max(64f, mapArea.rect.height * 0.12f);
        _compassRoot.sizeDelta = new Vector2(side, side + 22f);
        var ringRect = CreateRect("CompassRing", _compassRoot, new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(side, side));
        MapSymbolGraphic ring = ringRect.gameObject.AddComponent<MapSymbolGraphic>();
        ring.SetShape(MapSymbolShape.Ring);
        ring.color = mapConfig != null ? mapConfig.CompassRing : new Color(0.25f, 0.18f, 0.11f, 0.95f);
        ring.raycastTarget = false;
        var starRect = CreateRect("CompassStar", _compassRoot, new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(side * 0.84f, side * 0.84f));
        _compassStar = starRect.gameObject.AddComponent<MapCompassStarGraphic>();
        _compassStar.Configure(mapConfig, 0);
        _compassStar.raycastTarget = false;
        AddCompassTipLabel("N", new Vector2(0.5f, 1f), new Vector2(0f, -2f));
        AddCompassTipLabel("E", new Vector2(1f, 0.58f), new Vector2(-1f, 0f));
        AddCompassTipLabel("S", new Vector2(0.5f, 0.16f), new Vector2(0f, 2f));
        AddCompassTipLabel("W", new Vector2(0f, 0.58f), new Vector2(1f, 0f));
        _compassHeadingLabel = CreateText("CompassHeading", _compassRoot, "N 0°", 11f,
            mapConfig != null ? mapConfig.CardinalLabel : new Color(0.25f, 0.17f, 0.1f), TextAlignmentOptions.Center);
        RectTransform headingRect = _compassHeadingLabel.rectTransform;
        headingRect.anchorMin = headingRect.anchorMax = new Vector2(0.5f, 0f);
        headingRect.pivot = new Vector2(0.5f, 0f);
        headingRect.anchoredPosition = Vector2.zero;
        headingRect.sizeDelta = new Vector2(side + 20f, 18f);
    }

    private void AddCompassTipLabel(string value, Vector2 anchor, Vector2 offset)
    {
        TMP_Text label = CreateText("Compass" + value, _compassRoot, value, 11f,
            mapConfig != null ? mapConfig.CardinalLabel : new Color(0.25f, 0.17f, 0.1f), TextAlignmentOptions.Center);
        label.fontStyle = FontStyles.Bold;
        // Force TMP to initialize its text info before setting outline width, otherwise
        // SetOutlineThickness throws a NullReferenceException on a newly created component.
        label.ForceMeshUpdate();
        label.outlineWidth = 0.2f;
        label.outlineColor = mapConfig != null ? mapConfig.LabelOutline : Color.black;
        RectTransform rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = offset;
        rect.sizeDelta = new Vector2(18f, 18f);
    }

    public void SetMapRotation(float degrees)
    {
        _mapRotationDegrees = degrees;
        if (_mapContent != null) _mapContent.localRotation = Quaternion.Euler(0f, 0f, degrees);
        if (_compassRoot != null) _compassRoot.localRotation = Quaternion.Euler(0f, 0f, degrees);
    }

    private void BuildRouteDashes()
    {
        for (int i = 0; i < _routeDashes.Length; i++)
        {
            var dash = new GameObject("RouteDash_" + i, typeof(RectTransform), typeof(Image));
            dash.transform.SetParent(_mapContent, false);
            RectTransform rect = dash.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(12f, 3f);
            Image image = dash.GetComponent<Image>();
            image.color = new Color(0.94f, 0.67f, 0.12f, 0.95f);
            image.raycastTarget = false;
            _routeDashes[i] = rect;
            dash.SetActive(false);
        }
    }

    private void BuildPlayerSymbol()
    {
        _playerRoot = CreateSymbolRoot("PlayerArrow", _mapContent, new Vector2(36f, 42f));
        _playerOutlineRect = _playerRoot;
        _playerOutline = _playerRoot.gameObject.AddComponent<MapSymbolGraphic>();
        _playerOutline.SetShape(MapSymbolShape.Arrow);
        _playerOutline.color = Color.white;
        _playerOutline.raycastTarget = false;

        var arrowObject = new GameObject("BlueArrow", typeof(RectTransform));
        arrowObject.transform.SetParent(_playerRoot, false);
        RectTransform arrowRect = arrowObject.GetComponent<RectTransform>();
        Stretch(arrowRect, 5f);
        _playerArrow = arrowObject.AddComponent<MapSymbolGraphic>();
        _playerArrow.SetShape(MapSymbolShape.Arrow);
        _playerArrow.color = new Color(0.12f, 0.43f, 0.78f, 1f);
        _playerArrow.raycastTarget = false;
    }

    private void BuildObjectiveSymbol()
    {
        _objectiveRoot = CreateSymbolRoot("ObjectiveMarker", _mapContent, new Vector2(46f, 46f));
        _objectiveRingRect = _objectiveRoot;
        _objectiveRing = _objectiveRoot.gameObject.AddComponent<MapSymbolGraphic>();
        _objectiveRing.SetShape(MapSymbolShape.Ring);
        _objectiveRing.color = new Color(0.96f, 0.67f, 0.1f, 0.95f);
        _objectiveRing.raycastTarget = false;

        var diamondObject = new GameObject("ObjectiveDiamond", typeof(RectTransform));
        diamondObject.transform.SetParent(_objectiveRoot, false);
        RectTransform diamondRect = diamondObject.GetComponent<RectTransform>();
        diamondRect.sizeDelta = new Vector2(18f, 18f);
        _objectiveDiamond = diamondObject.AddComponent<MapSymbolGraphic>();
        _objectiveDiamond.SetShape(MapSymbolShape.Diamond);
        _objectiveDiamond.color = new Color(0.98f, 0.72f, 0.13f, 1f);
        _objectiveDiamond.raycastTarget = false;
        _objectiveRoot.gameObject.SetActive(false);
    }

    private void BuildMarkerPool()
    {
        int serializedCount = markers != null ? markers.Length : 0;
        int capacity = Mathf.Max(markerPoolSize, serializedCount);
        _markerPool = new MarkerVisual[capacity];
        _registeredMarkers.Capacity = Mathf.Max(_registeredMarkers.Capacity, capacity);
        for (int i = 0; i < capacity; i++)
            _markerPool[i] = CreateMarkerVisual(i);
    }

    private MarkerVisual CreateMarkerVisual(int index)
    {
        var rootObject = new GameObject("PlaceMarker_" + index, typeof(RectTransform));
        rootObject.transform.SetParent(_mapContent, false);
        RectTransform root = rootObject.GetComponent<RectTransform>();
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.sizeDelta = new Vector2(25f, 25f);

        var outline = rootObject.AddComponent<MapSymbolGraphic>();
        outline.SetShape(MapSymbolShape.Diamond);
        outline.color = new Color(0.22f, 0.18f, 0.13f, 0.92f);
        outline.raycastTarget = false;

        var fillObject = new GameObject("Symbol", typeof(RectTransform));
        fillObject.transform.SetParent(root, false);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        Stretch(fillRect, 4f);
        var fill = fillObject.AddComponent<MapSymbolGraphic>();
        fill.SetShape(MapSymbolShape.Diamond);
        fill.color = new Color(0.42f, 0.34f, 0.23f, 1f);
        fill.raycastTarget = false;

        var labelBackground = new GameObject("LabelBackground", typeof(RectTransform), typeof(Image));
        labelBackground.transform.SetParent(root, false);
        RectTransform labelRect = labelBackground.GetComponent<RectTransform>();
        labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0f);
        labelRect.pivot = new Vector2(0.5f, 0f);
        labelRect.anchoredPosition = new Vector2(0f, 8f);
        labelRect.sizeDelta = new Vector2(116f, 24f);
        Image background = labelBackground.GetComponent<Image>();
        background.color = new Color(0.97f, 0.9f, 0.74f, 0.9f);
        background.raycastTarget = false;

        TMP_Text label = CreateText("Label", labelBackground.transform, "", 14f,
            new Color(0.24f, 0.19f, 0.13f, 1f), TextAlignmentOptions.Center);
        label.fontStyle = FontStyles.Bold;
        // Force TMP to initialize its text info before setting outline width, otherwise
        // SetOutlineThickness throws a NullReferenceException on a newly created component.
        label.ForceMeshUpdate();
        label.outlineWidth = 0.16f;
        label.outlineColor = new Color(0.08f, 0.06f, 0.04f, 1f);
        Stretch(label.rectTransform, 3f);

        var visual = new MarkerVisual
        {
            root = root,
            fillRect = fillRect,
            outline = outline,
            fill = fill,
            labelBackground = labelBackground,
            labelRect = labelRect,
            label = label
        };
        rootObject.SetActive(false);
        return visual;
    }

    private void RegisterSerializedMarkers()
    {
        if (markers == null)
            return;

        for (int i = 0; i < markers.Length; i++)
        {
            MapMarker marker = markers[i];
            if (marker == null || marker.worldTarget == null)
                continue;
            if (string.IsNullOrEmpty(marker.label))
                marker.label = "Place";
            _markerPool[_registeredMarkers.Count].displayLabel = ShortenLabel(marker.label);
            _registeredMarkers.Add(marker);
        }
    }

    private void UpdateMapView()
    {
        if (!_built || mapArea == null || _mapContent == null)
            return;

        Vector2 viewportSize = mapArea.rect.size;
        if (viewportSize.x <= 0f || viewportSize.y <= 0f)
            viewportSize = _lastViewportSize;
        if (viewportSize.x <= 0f || viewportSize.y <= 0f)
            return;

        if (viewportSize != _lastViewportSize)
        {
            _lastViewportSize = viewportSize;
            _mapContent.sizeDelta = viewportSize;
        }

        _zoom = Mathf.Clamp(_zoom, 1f, Mathf.Max(1f, maximumZoom));
        _mapContent.localScale = Vector3.one * _zoom;
        _mapContent.localRotation = Quaternion.Euler(0f, 0f, _mapRotationDegrees);
        if (_compassRoot != null)
            _compassRoot.localRotation = Quaternion.Euler(0f, 0f, _mapRotationDegrees);
        UpdateCompassHeading();
        Vector2 playerPosition = player != null ? WorldToMapLocal(player.position) : Vector2.zero;
        Vector2 translation = _wholeIsland ? Vector2.zero : -playerPosition * _zoom;
        float limitX = Mathf.Max(0f, (viewportSize.x * _zoom - viewportSize.x) * 0.5f);
        float limitY = Mathf.Max(0f, (viewportSize.y * _zoom - viewportSize.y) * 0.5f);
        translation.x = Mathf.Clamp(translation.x, -limitX, limitX);
        translation.y = Mathf.Clamp(translation.y, -limitY, limitY);
        _mapContent.anchoredPosition = translation;

        Vector3 inverseZoom = Vector3.one / _zoom;
        if (player != null)
        {
            SetActive(_playerRoot.gameObject, true);
            _playerRoot.anchoredPosition = playerPosition;
            _playerRoot.localScale = inverseZoom;
            _playerRoot.localRotation = Quaternion.Euler(0f, 0f, -player.eulerAngles.y);
        }
        else
        {
            SetActive(_playerRoot.gameObject, false);
        }

        for (int i = 0; i < _registeredMarkers.Count; i++)
        {
            MapMarker marker = _registeredMarkers[i];
            MarkerVisual visual = _markerPool[i];
            bool visible = marker.worldTarget != null && !marker.startHidden
                && (marker.kind != MarkerKind.Danger || marker.known);
            SetActive(visual.root.gameObject, visible);
            if (!visible)
                continue;

            visual.mapPosition = WorldToMapLocal(marker.worldTarget.position);
            visual.root.anchoredPosition = visual.mapPosition;
            visual.root.localScale = inverseZoom;
            if (visual.label.text != visual.displayLabel)
                visual.label.text = visual.displayLabel;
            Color fillColor = marker.kind == MarkerKind.Danger
                ? new Color(0.74f, 0.19f, 0.15f, 1f)
                : new Color(0.42f, 0.34f, 0.23f, 1f);
            if (visual.fill.color != fillColor)
                visual.fill.color = fillColor;
        }

        if (_objectiveIsSet)
        {
            if (_objectiveTarget != null)
                _objectivePosition = _objectiveTarget.position;
            Vector2 objectiveMapPosition = WorldToMapLocal(_objectivePosition);
            _objectiveRoot.anchoredPosition = objectiveMapPosition;
            _objectiveRoot.localScale = inverseZoom;
            if (player != null)
                UpdateDashedRoute(playerPosition, objectiveMapPosition, inverseZoom);
        }

        ResolveLabelCollisions();
    }

    private void UpdateCompassHeading()
    {
        if (headingCamera == null || _compassStar == null) return;
        Vector3 forward = headingCamera.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) return;
        float yaw = Mathf.Repeat(Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg - _mapRotationDegrees, 360f);
        int sector = Mathf.RoundToInt(yaw / 45f) & 7;
        if (sector == _headingSector) return;
        _headingSector = sector;
        _compassStar.SetHighlightedDirection(sector);
        MapConfig.DirectionStyle style = mapConfig != null ? mapConfig.GetDirection(sector) : default;
        string label = !string.IsNullOrEmpty(style.label) ? style.label : (sector * 45).ToString();
        if (_compassHeadingLabel != null)
            _compassHeadingLabel.text = label + " " + (sector * 45).ToString() + "°";
    }

    private void UpdateDashedRoute(Vector2 from, Vector2 to, Vector3 inverseZoom)
    {
        Vector2 delta = to - from;
        float distance = delta.magnitude;
        int count = Mathf.Clamp(Mathf.CeilToInt(distance / 22f), 1, _routeDashes.Length);
        float step = 1f / count;
        Vector2 direction = distance > 0.01f ? delta / distance : Vector2.right;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        for (int i = 0; i < _routeDashes.Length; i++)
        {
            RectTransform dash = _routeDashes[i];
            bool visible = i < count && i % 2 == 0 && distance > 12f;
            SetActive(dash.gameObject, visible);
            if (!visible)
                continue;

            float start = i * step;
            float end = Mathf.Min(1f, start + step * 0.62f);
            Vector2 segmentStart = Vector2.Lerp(from, to, start);
            Vector2 segmentEnd = Vector2.Lerp(from, to, end);
            Vector2 segment = segmentEnd - segmentStart;
            dash.anchoredPosition = (segmentStart + segmentEnd) * 0.5f;
            dash.sizeDelta = new Vector2(segment.magnitude, 3f);
            dash.localRotation = Quaternion.Euler(0f, 0f, angle);
            dash.localScale = inverseZoom;
        }
    }

    private void ResolveLabelCollisions()
    {
        for (int i = 0; i < _registeredMarkers.Count; i++)
        {
            MapMarker marker = _registeredMarkers[i];
            MarkerVisual visual = _markerPool[i];
            bool visible = marker.worldTarget != null && !marker.startHidden
                && (marker.kind != MarkerKind.Danger || marker.known);
            if (!visible)
                continue;

            int overlapCount = 0;
            for (int j = 0; j < i; j++)
            {
                MapMarker earlier = _registeredMarkers[j];
                bool earlierVisible = earlier.worldTarget != null && !earlier.startHidden
                    && (earlier.kind != MarkerKind.Danger || earlier.known);
                if (earlierVisible && Vector2.Distance(visual.mapPosition, _markerPool[j].mapPosition) < 72f)
                    overlapCount++;
            }

            bool showLabel = overlapCount < 2;
            SetActive(visual.labelBackground, showLabel);
            RectTransform labelRect = visual.labelRect;
            labelRect.anchoredPosition = new Vector2(0f, 8f + overlapCount * 25f);
            if (overlapCount == 1)
                labelRect.anchoredPosition += new Vector2((i % 2 == 0) ? -25f : 25f, 0f);
        }
    }

    private void UpdatePulse()
    {
        float pulse = 1f + 0.07f * Mathf.Sin(_pulseTime * 3.1f);
        if (_playerOutlineRect != null)
            _playerOutlineRect.localScale = Vector3.one * pulse / _zoom;
        if (_objectiveRingRect != null)
            _objectiveRingRect.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(_pulseTime * 3.4f)) / _zoom;
    }

    private void UpdateScaleBar(bool force)
    {
        if (_scaleBar == null || mapArea == null)
            return;
        if (!force && Mathf.Abs(_lastScaleZoom - _zoom) < 0.001f)
            return;

        _lastScaleZoom = _zoom;
        float visibleMeters = WorldWidth / _zoom * metersPerWorldUnit;
        float targetDistance = Mathf.Max(1f, visibleMeters / 6f);
        float magnitude = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(targetDistance)));
        float normalized = targetDistance / magnitude;
        float scaleDistance = (normalized >= 5f ? 5f : normalized >= 2f ? 2f : 1f) * magnitude;
        float barWidth = mapArea.rect.width * (scaleDistance / Mathf.Max(1f, visibleMeters));
        _scaleBar.sizeDelta = new Vector2(Mathf.Clamp(barWidth, 28f, mapArea.rect.width * 0.42f), 4f);
        if (_scaleLabel != null)
            _scaleLabel.text = scaleDistance >= 1000f
                ? (scaleDistance / 1000f).ToString("0.#") + " km"
                : scaleDistance.ToString("0") + " m";
    }

    private void UpdateWholeIslandButton()
    {
        if (_wholeIslandButtonLabel != null)
            _wholeIslandButtonLabel.text = _wholeIsland ? "CENTER ON PLAYER" : "WHOLE ISLAND";
    }

    private void ZoomBy(float multiplier)
    {
        _wholeIsland = false;
        _zoom = Mathf.Clamp(_zoom * multiplier, 1f, Mathf.Max(1f, maximumZoom));
        UpdateWholeIslandButton();
        UpdateScaleBar(true);
        UpdateMapView();
    }

    private void SetObjectiveLabel(string label)
    {
        _objectiveName = ShortenLabel(string.IsNullOrWhiteSpace(label) ? "NEXT" : label);
        if (_objectiveLabel != null)
            _objectiveLabel.text = "NEXT: " + _objectiveName;
    }

    private void SetActiveDashes(bool active)
    {
        if (_routeDashes == null)
            return;
        for (int i = 0; i < _routeDashes.Length; i++)
            SetActive(_routeDashes[i] != null ? _routeDashes[i].gameObject : null, active);
    }

    private Vector2 WorldToMapLocal(Vector3 world)
    {
        float width = Mathf.Max(0.001f, worldMax.x - worldMin.x);
        float height = Mathf.Max(0.001f, worldMax.y - worldMin.y);
        float nx = Mathf.Clamp01((world.x - worldMin.x) / width);
        float ny = Mathf.Clamp01((world.z - worldMin.y) / height);
        Vector2 size = _mapContent != null ? _mapContent.rect.size : mapArea.rect.size;
        return new Vector2((nx - 0.5f) * size.x, (ny - 0.5f) * size.y);
    }

    private float WorldWidth => Mathf.Max(0.001f, worldMax.x - worldMin.x);

    private float GetDefaultZoom()
    {
        float targetWidthWorld = defaultVisibleWidthMeters / Mathf.Max(0.1f, metersPerWorldUnit);
        return Mathf.Clamp(WorldWidth / Mathf.Max(0.1f, targetWidthWorld), 1f, Mathf.Max(1f, maximumZoom));
    }

    private Texture2D CreateFallbackMap()
    {
        const int size = 256;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, false)
        {
            name = "FallbackParchmentIslandMap",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        Color32[] pixels = new Color32[size * size];
        Color32 paper = new Color32(203, 183, 141, 255);
        Color32 sea = new Color32(113, 145, 148, 255);
        Color32 land = new Color32(133, 111, 77, 255);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1) - 0.5f) / 0.43f;
                float ny = (y / (float)(size - 1) - 0.5f) / 0.46f;
                float radius = Mathf.Sqrt(nx * nx + ny * ny);
                Color32 pixel = radius < 1f ? land : sea;
                if (Mathf.Abs(radius - 1f) < 0.035f)
                    pixel = paper;
                pixels[y * size + x] = pixel;
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        _runtimeFallbackMap = texture;
        return texture;
    }

    private void SetActive(RectTransform rect, bool active)
    {
        if (rect != null)
            SetActive(rect.gameObject, active);
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active)
            target.SetActive(active);
    }

    private RectTransform CreateSymbolRoot(string objectName, Transform parent, Vector2 size)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        return rect;
    }

    private TMP_Text CreateText(string objectName, Transform parent, string value, float fontSize, Color color, TextAlignmentOptions alignment)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null)
            text.font = TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private RectTransform CreateRect(string objectName, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static string ShortenLabel(string label)
    {
        if (label == null || label.Length <= 14)
            return label ?? string.Empty;
        return label.Substring(0, 14);
    }
}
