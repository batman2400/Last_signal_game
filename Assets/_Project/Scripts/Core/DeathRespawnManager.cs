using System.Collections;
using System.Collections.Generic;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public sealed class DeathRespawnManager : MonoBehaviour
{
    private sealed class Checkpoint
    {
        public int Act;
        public Vector3 Position;
        public GameStateManager.ProgressSnapshot Progress;
        public Dictionary<string, int> Inventory;
    }

    public static DeathRespawnManager Instance { get; private set; }
    private readonly Dictionary<int, Checkpoint> _checkpoints = new Dictionary<int, Checkpoint>();
    private Canvas _canvas;
    private TextMeshProUGUI _subtitle;
    private GameObject _panel;
    private bool _respawning;
    private object _overlayOwner = new object();
    private PlayerVitals _boundVitals;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildOverlay();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start() => StartCoroutine(CaptureInitialCheckpoint());

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    private IEnumerator CaptureInitialCheckpoint()
    {
        yield return null;
        BindVitals();
        if (!_checkpoints.ContainsKey(1)) CaptureActCheckpoint(1);
    }

    public void CaptureActCheckpoint(int act)
    {
        Transform player = FindPlayer();
        Vector3 position = player != null ? player.position : Vector3.zero;
        if (act == 2) position = FindAnchor("RangePost2", new Vector3(706f, 0f, 780f));
        else if (act == 3) position = FindAnchor("BearClearing", position);
        else if (act == 4) position = FindAnchor("UniversityAnchor", position);
        GameStateManager state = GameStateManager.Instance;
        SimpleInventory inventory = player != null ? player.GetComponent<SimpleInventory>() : null;
        _checkpoints[act] = new Checkpoint { Act = act, Position = position, Progress = state != null ? state.CaptureProgress() : null, Inventory = inventory != null ? inventory.CaptureContents() : new Dictionary<string, int>() };
    }

    private static Vector3 FindAnchor(string name, Vector3 fallback)
    {
        GameObject anchor = GameObject.Find(name);
        Vector3 result = anchor != null ? anchor.transform.position + anchor.transform.forward * 8f : fallback;
        if (anchor != null && name == "RangePost2") result = anchor.transform.position;
        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null) result.y = terrain.SampleHeight(result) + terrain.transform.position.y + 0.1f;
        return result;
    }

    private static Transform FindPlayer()
    {
        FirstPersonController controller = FindAnyObjectByType<FirstPersonController>();
        return controller != null ? controller.transform : null;
    }

    public void ShowDeath(string reason)
    {
        if (_panel == null || _panel.activeSelf) return;
        int current = GameStateManager.Instance != null ? Mathf.Max(1, GameStateManager.Instance.CurrentAct) : 1;
        int target = Mathf.Max(1, current - 2);
        _subtitle.text = "Going back to Act " + target + (string.IsNullOrEmpty(reason) || reason == "You Died" ? string.Empty : "\n" + reason);
        _panel.SetActive(true);
        UIInputState.Push(_overlayOwner, null, true, false);
    }

    public void TestDeath() => ShowDeath("Test Death");

    public void Respawn()
    {
        if (_respawning) return;
        int current = GameStateManager.Instance != null ? Mathf.Max(1, GameStateManager.Instance.CurrentAct) : 1;
        int target = Mathf.Max(1, current - 2);
        if (!_checkpoints.TryGetValue(target, out Checkpoint checkpoint))
        {
            CaptureActCheckpoint(target);
            _checkpoints.TryGetValue(target, out checkpoint);
        }
        _respawning = true;
        UIInputState.Clear();
        if (GameStateManager.Instance != null) GameStateManager.Instance.LoadByName(GameStateManager.IslandScene);
        StartCoroutine(ApplyCheckpoint(checkpoint));
    }

    private IEnumerator ApplyCheckpoint(Checkpoint checkpoint)
    {
        yield return null;
        yield return null;
        GameStateManager state = GameStateManager.Instance;
        if (state != null && checkpoint != null) state.RestoreProgress(checkpoint.Progress);
        Transform player = FindPlayer();
        if (player != null && checkpoint != null)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.position = checkpoint.Position;
            if (cc != null) cc.enabled = true;
            SimpleInventory inv = player.GetComponent<SimpleInventory>();
            if (inv != null) inv.RestoreContents(checkpoint.Inventory);
            PlayerVitals vitals = player.GetComponent<PlayerVitals>();
            if (vitals != null) vitals.ResetForRespawn();
        }
        if (checkpoint != null && checkpoint.Act == 1)
        {
            Act1FlowManager flow = FindAnyObjectByType<Act1FlowManager>();
            if (flow != null) flow.SendMessage("RestartAfterRespawn", SendMessageOptions.DontRequireReceiver);
        }
        _panel.SetActive(false);
        UIInputState.Pop(_overlayOwner);
        Time.timeScale = 1f;
        _respawning = false;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (_panel != null) _panel.transform.SetAsLastSibling();
        StartCoroutine(RebindAfterSceneLoad());
    }

    private IEnumerator RebindAfterSceneLoad()
    {
        yield return null;
        BindVitals();
    }

    private void BindVitals()
    {
        PlayerVitals current = FindAnyObjectByType<PlayerVitals>();
        if (current == _boundVitals) return;
        if (_boundVitals != null) _boundVitals.onDied.RemoveListener(HandlePlayerDeath);
        _boundVitals = current;
        if (_boundVitals != null) _boundVitals.onDied.AddListener(HandlePlayerDeath);
    }

    private void HandlePlayerDeath() => ShowDeath("You Died");

    private void BuildOverlay()
    {
        GameObject root = new GameObject("DeathRespawnOverlay", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        _canvas = root.GetComponent<Canvas>(); _canvas.renderMode = RenderMode.ScreenSpaceOverlay; _canvas.sortingOrder = 32000;
        root.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        _panel = new GameObject("DeathPanel", typeof(RectTransform), typeof(Image)); _panel.transform.SetParent(root.transform, false);
        RectTransform panelRect = _panel.GetComponent<RectTransform>(); panelRect.anchorMin = Vector2.zero; panelRect.anchorMax = Vector2.one; panelRect.offsetMin = Vector2.zero; panelRect.offsetMax = Vector2.zero;
        _panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.92f);
        TextMeshProUGUI title = CreateText(_panel.transform, "YOU DIED", 54, new Vector2(0.5f, 0.62f));
        title.alignment = TextAlignmentOptions.Center;
        _subtitle = CreateText(_panel.transform, "Going back to Act 1", 26, new Vector2(0.5f, 0.48f)); _subtitle.alignment = TextAlignmentOptions.Center;
        GameObject buttonGo = new GameObject("RespawnButton", typeof(RectTransform), typeof(Image), typeof(Button)); buttonGo.transform.SetParent(_panel.transform, false);
        RectTransform buttonRect = buttonGo.GetComponent<RectTransform>(); buttonRect.anchorMin = new Vector2(.5f,.34f); buttonRect.anchorMax = new Vector2(.5f,.34f); buttonRect.sizeDelta = new Vector2(240,64);
        buttonGo.GetComponent<Image>().color = new Color(.65f,.12f,.1f,1f); buttonGo.GetComponent<Button>().onClick.AddListener(Respawn);
        TextMeshProUGUI buttonText = CreateText(buttonGo.transform, "RESPAWN", 24, new Vector2(.5f,.5f)); buttonText.alignment = TextAlignmentOptions.Center;
        _panel.SetActive(false);
    }

    private static TextMeshProUGUI CreateText(Transform parent, string text, float size, Vector2 anchor)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>(); rt.anchorMin = anchor; rt.anchorMax = anchor; rt.sizeDelta = new Vector2(700,80);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>(); tmp.text = text; tmp.fontSize = size; tmp.color = Color.white; tmp.raycastTarget = false; return tmp;
    }

    private void Update()
    {
        if (_panel != null && _panel.activeSelf && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) Respawn();
    }
}
