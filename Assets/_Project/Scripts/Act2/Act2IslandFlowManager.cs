using System.Collections;
#if UNITY_EDITOR
using UnityEditor;
#endif
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(50)]
public class Act2IslandFlowManager : MonoBehaviour
{
    private enum Act2Phase
    {
        GoToPost2,
        GetItems,
        Done
    }

    [SerializeField] private ObjectiveManager objectives;
    [SerializeField] private MapUI map;
    [SerializeField] private CompassHUD compass;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private PlayerVitals vitals;
    [SerializeField] private StarterAssetsInputs inputs;
    [SerializeField] private Transform post2Target;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject deathPanel;
    [SerializeField] private GameObject completePanel;
    [SerializeField] private TMP_Text completeHint;
    [SerializeField] private TMP_Text deathText;

    public static Act2IslandFlowManager Instance { get; private set; }

    public static bool BlocksGameplay =>
        Instance != null && (Instance._paused || Instance._complete || Instance._ending || (Instance.inventory != null && Instance.inventory.IsOpen));

    public static bool BlocksMap =>
        Instance != null && (Instance._paused || Instance._ending);

    public static bool MapIsOpen =>
        Instance != null && Instance.map != null && Instance.map.IsOpen;

    private bool _paused;
    private bool _complete;
    private bool _actFinished;
    private bool _ending;
    private bool _started;
    private Act2Phase _phase;
    private float _nextProximityCheck;
    private Transform _playerTransform;
    private GameplayHint _gameplayHint;
    private readonly object _pauseKey = new object();
    private readonly object _endingKey = new object();
    private readonly object _completeKey = new object();
    private readonly object _lookKey = new object();

    public bool IsStarted => _started;
    public string CurrentPhaseName => _started ? _phase.ToString() : "WaitingForAct1";
    public Transform ObjectiveTargetForAudit => _phase == Act2Phase.GoToPost2 ? post2Target : null;
    public Transform Post2TargetForAudit => post2Target;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    private void OnEnable()
    {
        UIInputState.RegisterPauseHandler(this, CanOpenPause, TogglePause);
        if (vitals != null) vitals.onDied.AddListener(HandleDeath);
        if (inventory != null) inventory.OnInventoryChanged += HandleInventory;
    }

    private void OnDisable()
    {
        UIInputState.UnregisterPauseHandler(this);
        if (vitals != null) vitals.onDied.RemoveListener(HandleDeath);
        if (inventory != null) inventory.OnInventoryChanged -= HandleInventory;
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    private void Start()
    {
        if (Act1FlowManager.Instance == null)
            UIInputState.ResetForScene(inputs);
        _gameplayHint = FindAnyObjectByType<GameplayHint>(FindObjectsInactive.Include);
        _playerTransform = inputs != null ? inputs.transform : inventory != null ? inventory.transform : FindAnyObjectByType<CharacterController>()?.transform;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (deathPanel != null) deathPanel.SetActive(false);
        if (completePanel != null) completePanel.SetActive(false);

        GameStateManager state = GameStateManager.Instance;
        bool shouldStart = Act1FlowManager.Instance == null || (state != null && state.Act1Done);
        if (shouldStart)
            BeginAct2();
    }

    public void BeginAct2()
    {
        if (_started || _ending || _complete)
            return;

        _started = true;
        GameStateManager state = GameStateManager.Instance;
        if (state != null)
        {
            state.EnterAct(2);
            state.ApplyGearTo(inventory);
        }
        DeathRespawnManager.Instance?.CaptureActCheckpoint(2);

        UnlockAct2Zones();
        if (vitals != null) vitals.BeginSurvivalDrain();
        if (map != null) map.EnableMap();
        if (compass != null) compass.EnableCompass();

        SetPhase(Act2Phase.GoToPost2);
    }

    private static void UnlockAct2Zones()
    {
        ZoneActivator[] activators = FindObjectsByType<ZoneActivator>(FindObjectsInactive.Include);
        for (int i = 0; i < activators.Length; i++)
        {
            if (activators[i] == null) continue;
            activators[i].SetStoryUnlocked("RangePost2", true);
        }
    }

    private void Update()
    {
        if (!_started)
            return;

        var keyboard = Keyboard.current;
        if (keyboard == null || _ending) return;

        if (_complete)
        {
            if (keyboard.rKey.wasPressedThisFrame) RestartAct();
            else if (keyboard.nKey.wasPressedThisFrame) TryAct3();
            return;
        }

        if (_paused)
        {
            if (keyboard.rKey.wasPressedThisFrame) RestartAct();
            else if (keyboard.qKey.wasPressedThisFrame) QuitGame();
            return;
        }

        if (_actFinished)
        {
            if (keyboard.rKey.wasPressedThisFrame) RestartAct();
            else if (keyboard.nKey.wasPressedThisFrame) TryAct3();
            return;
        }

        UpdatePhaseProximity();
    }

    private const float Post2ReachDistanceMeters = 6f;

    private void UpdatePhaseProximity()
    {
        if (Time.unscaledTime < _nextProximityCheck) return;
        _nextProximityCheck = Time.unscaledTime + 0.1f;
        Transform player = ResolvePlayerTransform();
        if (player == null)
            return;

        if (_phase == Act2Phase.GoToPost2 && post2Target != null && HorizontalDistance(player.position, post2Target.position) <= Post2ReachDistanceMeters)
        {
            SetPhase(Act2Phase.GetItems);
        }
    }

    private Transform ResolvePlayerTransform()
    {
        return _playerTransform;
    }

    private static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    public void SetLookEnabled(bool enabled)
    {
        bool allow = enabled && !_paused && !_complete && !_ending;
        if (allow)
            UIInputState.Pop(_lookKey);
        else
            UIInputState.Push(_lookKey, null, pauseTime: false, dismissible: false);
    }

    private void SetPhase(Act2Phase phase)
    {
        _phase = phase;
        ObjectiveBeam.Clear();

        switch (phase)
        {
            case Act2Phase.GoToPost2:
                _gameplayHint?.Show("Find Range Post 2.");
                if (objectives != null)
                    objectives.SetAll("Objective: Find Range Post 2", "Status: Map read; survival drain started", "The Crossbow, Bolts and Lighter are at the post");
                if (map != null && post2Target != null)
                {
                    map.RevealMarker("Range Post 2");
                    map.SetMapObjective(post2Target, "Range Post 2");
                }
                ObjectiveBeam.Show(post2Target, label: "Range Post 2");
                break;
            case Act2Phase.GetItems:
                _gameplayHint?.Show("Open the crate (E) and take the Crossbow, Bolts and Lighter.");
                if (objectives != null)
                    objectives.SetAll("Objective: Get the supplies", "Status: Range Post 2 reached", "Crossbow, Crossbow Bolts and Lighter");
                if (map != null) map.ClearMapObjective();
                ObjectiveBeam.Clear();
                break;
            case Act2Phase.Done:
                CompleteAct();
                break;
        }
    }

    private void HandleDeath()
    {
        DeathRespawnManager manager = DeathRespawnManager.Instance;
        if (manager != null) { manager.ShowDeath("You Died"); return; }
        if (_ending || _complete) return;
        _ending = true; _paused = false;
        UIInputState.Push(_endingKey, null, pauseTime: true, dismissible: false);
        if (deathPanel != null) deathPanel.SetActive(true);
        if (deathText != null) deathText.text = "You Died";
        var controller = FindAnyObjectByType<FirstPersonController>();
        if (controller != null) controller.enabled = false;
        StartCoroutine(ReloadAfter(1.6f));
    }

    private void HandleInventory()
    {
        if (inventory == null) return;
        bool hasCrossbow = inventory.GetCount("Crossbow") > 0;
        bool hasBolts = inventory.GetCount("Crossbow Bolts") > 0;
        bool hasLighter = inventory.GetCount("Lighter") > 0;
        if (_phase == Act2Phase.GetItems && hasCrossbow && hasBolts && hasLighter)
        {
            GameStateManager state = GameStateManager.Instance;
            if (state != null)
            {
                state.MarkAct2WeaponObtained();
                state.MarkAct2LighterObtained();
            }
            SetPhase(Act2Phase.Done);
        }
    }

    private void TogglePause()
    {
        _paused = !_paused;
        if (pausePanel != null) pausePanel.SetActive(_paused);
        if (_paused)
            UIInputState.Push(_pauseKey, TogglePause, pauseTime: true, dismissible: true, pauseMenu: true);
        else
            UIInputState.Pop(_pauseKey);
    }

    private bool CanOpenPause() => isActiveAndEnabled && _started && !_paused && !_complete && !_ending;

    private void CompleteAct()
    {
        if (_ending || _complete || _actFinished) return;
        _actFinished = true;
        UIInputState.Pop(_completeKey);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (completePanel != null) completePanel.SetActive(false);
        if (map != null && map.IsOpen) map.BringToFront();
        if (completeHint != null) completeHint.text = "R  Replay Act 2";
        if (objectives != null)
            objectives.SetAll("Objective: Kill the boar", "Status: Crossbow, Bolts and Lighter acquired", "Follow the red beam to the boar");
        _gameplayHint?.Show("Act 2 complete. Kill the boar in the clearing - follow the red beam.");
        GameStateManager state = GameStateManager.Instance;
        if (state != null) state.MarkAct2Done();
        if (map != null) map.ClearMapObjective();
        ObjectiveBeam.Clear();

        // Show the boar objective immediately instead of waiting for the next Act 3 poll.
        Act3IslandFlowManager act3 = Act3IslandFlowManager.Instance != null
            ? Act3IslandFlowManager.Instance
            : FindAnyObjectByType<Act3IslandFlowManager>(FindObjectsInactive.Include);
        if (act3 != null)
            act3.ForceUnlockAct3();
    }

    private void RestartAct()
    {
        UIInputState.Clear();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void TryAct3()
    {
        var state = GameStateManager.Instance;
        if (state != null && state.LoadByName(GameStateManager.Act3Scene)) return;
        if (completeHint != null) completeHint.text = "Act 3 is not in Build Settings.\nR  Replay Act 2";
    }

    private IEnumerator ReloadAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        UIInputState.Clear();
        RestartAct();
    }
}
