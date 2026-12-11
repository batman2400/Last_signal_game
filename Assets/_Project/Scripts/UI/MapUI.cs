using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class MapUI : MonoBehaviour
{
    [Serializable]
    public class MapMarker
    {
        public string label;
        public Transform worldTarget;
        public Color color = Color.white;
        public bool startHidden;
    }

    [SerializeField] private GameObject panel;
    [SerializeField] private RectTransform mapArea;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private Transform player;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private string mapItemName = "Map";
    [SerializeField] private Vector2 worldMin;
    [SerializeField] private Vector2 worldMax = new Vector2(220f, 220f);
    [SerializeField] private MapMarker[] markers;

    public UnityEvent onMapRead;

    private readonly Dictionary<string, GameObject> _markerObjects = new Dictionary<string, GameObject>();
    private readonly HashSet<string> _pendingReveals = new HashSet<string>();
    private RectTransform _playerMarker;
    private bool _unlocked;
    private bool _read;
    private bool _built;

    public bool IsOpen => panel != null && panel.activeSelf;

    private void Start()
    {
        BuildMarkers();
    }

    public void EnableMap()
    {
        _unlocked = true;
    }

    public void RevealMarker(string label)
    {
        if (string.IsNullOrEmpty(label))
            return;

        if (_markerObjects.TryGetValue(label, out GameObject marker) && marker != null)
        {
            marker.SetActive(true);
            return;
        }

        _pendingReveals.Add(label);
    }

    private void Update()
    {
        if (Keyboard.current != null
            && Keyboard.current.mKey.wasPressedThisFrame
            && !MapInputBlocked())
        {
            if (IsOpen)
                Close();
            else
                Open();
        }

        if (IsOpen)
            MovePlayerMarker();
    }

    public void BringToFront()
    {
        if (panel != null)
            panel.transform.SetAsLastSibling();
    }

    public void Open()
    {
        bool owned = _unlocked || (inventory != null && inventory.GetCount(mapItemName) > 0);
        if (!owned)
            return;

        if (panel != null)
        {
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
        }

        if (sfx != null)
            sfx.PlayPage();

        PushLook(false);
        MovePlayerMarker();

        if (_read)
            return;

        _read = true;
        onMapRead?.Invoke();
    }

    public void Close()
    {
        if (panel != null)
            panel.SetActive(false);

        if (!Act1FlowManager.BlocksGameplay
            && !Act2FlowManager.BlocksGameplay
            && !Act3FlowManager.BlocksGameplay
            && !Act4FlowManager.BlocksGameplay)
            PushLook(true);
    }

    private static bool MapInputBlocked()
    {
        return Act1FlowManager.BlocksGameplay
            || Act1FlowManager.IsReading
            || Act2FlowManager.BlocksGameplay
            || Act3FlowManager.BlocksMap
            || Act4FlowManager.BlocksMap;
    }

    private static void PushLook(bool enabled)
    {
        if (Act1FlowManager.Instance != null)
            Act1FlowManager.Instance.SetLookEnabled(enabled);
        if (Act2FlowManager.Instance != null)
            Act2FlowManager.Instance.SetLookEnabled(enabled);
        if (Act3FlowManager.Instance != null)
            Act3FlowManager.Instance.SetLookEnabled(enabled);
        if (Act4FlowManager.Instance != null)
            Act4FlowManager.Instance.SetLookEnabled(enabled);
    }

    private void BuildMarkers()
    {
        if (_built || mapArea == null || markers == null)
            return;

        _built = true;
        var font = TMP_Settings.defaultFontAsset;

        for (int i = 0; i < markers.Length; i++)
        {
            MapMarker marker = markers[i];
            if (marker == null || marker.worldTarget == null)
                continue;

            var dot = new GameObject(marker.label, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            dot.transform.SetParent(mapArea, false);
            var rt = dot.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(14f, 14f);
            Place(rt, marker.worldTarget.position);
            var image = dot.GetComponent<UnityEngine.UI.Image>();
            image.color = marker.color;
            image.raycastTarget = false;

            var textGo = new GameObject("Label", typeof(RectTransform));
            textGo.transform.SetParent(dot.transform, false);
            var textRt = textGo.GetComponent<RectTransform>();
            textRt.anchorMin = textRt.anchorMax = new Vector2(0.5f, 0f);
            textRt.pivot = new Vector2(0.5f, 1f);
            textRt.anchoredPosition = new Vector2(0f, -2f);
            textRt.sizeDelta = new Vector2(240f, 40f);
            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            if (font != null)
                tmp.font = font;
            tmp.text = marker.label;
            tmp.fontSize = 16f;
            tmp.alignment = TextAlignmentOptions.Top;
            tmp.color = marker.color;
            tmp.raycastTarget = false;
            _markerObjects[marker.label] = dot;
            if (marker.startHidden && !_pendingReveals.Contains(marker.label))
                dot.SetActive(false);
        }

        foreach (string label in _pendingReveals)
        {
            if (_markerObjects.TryGetValue(label, out GameObject revealed) && revealed != null)
                revealed.SetActive(true);
        }

        var playerGo = new GameObject("PlayerMarker", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        playerGo.transform.SetParent(mapArea, false);
        _playerMarker = playerGo.GetComponent<RectTransform>();
        _playerMarker.sizeDelta = new Vector2(12f, 12f);
        var playerImage = playerGo.GetComponent<UnityEngine.UI.Image>();
        playerImage.color = Color.white;
        playerImage.raycastTarget = false;
    }

    private void MovePlayerMarker()
    {
        if (_playerMarker == null || player == null)
            return;

        Place(_playerMarker, player.position);
    }

    private void Place(RectTransform rt, Vector3 world)
    {
        float nx = Mathf.InverseLerp(worldMin.x, worldMax.x, world.x);
        float ny = Mathf.InverseLerp(worldMin.y, worldMax.y, world.z);
        rt.anchorMin = rt.anchorMax = new Vector2(nx, ny);
        rt.anchoredPosition = Vector2.zero;
    }
}
