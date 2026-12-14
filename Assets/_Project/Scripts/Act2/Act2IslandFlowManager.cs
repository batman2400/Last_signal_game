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
        Road,
        Post2,
        GetWeapon,
        Done
    }

    [SerializeField] private ObjectiveManager objectives;
    [SerializeField] private MapUI map;
    [SerializeField] private CompassHUD compass;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private PlayerVitals vitals;
    [SerializeField] private StarterAssetsInputs inputs;
    [SerializeField] private Transform tankTarget;
    [SerializeField] private Transform post2Target;
    [SerializeField] private Transform crateTarget;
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
    private Transform _playerTransform;
    private GameplayHint _gameplayHint;
    private readonly object _pauseKey = new object();
    private readonly object _endingKey = new object();
    private readonly object _completeKey = new object();
    private readonly object _lookKey = new object();

    public bool IsStarted => _started;
    public string CurrentPhaseName => _started ? _phase.ToString() : "WaitingForAct1";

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

        UnlockAct2Zones();
        if (vitals != null) vitals.BeginSurvivalDrain();
        if (map != null) map.EnableMap();
        if (compass != null) compass.EnableCompass();

        SetPhase(Act2Phase.Road);
    }

    private static void UnlockAct2Zones()
    {
        ZoneActivator[] activators = FindObjectsByType<ZoneActivator>(FindObjectsInactive.Include);
        for (int i = 0; i < activators.Length; i++)
        {
            if (activators[i] == null) continue;
            activators[i].SetStoryUnlocked("Tank", true);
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

    // The tank and post are 30 m apart, so these phase radii cannot overlap.
    private const float TankReachDistanceMeters = 18f;
    private const float Post2ReachDistanceMeters = 8f;

    private void UpdatePhaseProximity()
    {
        Transform player = ResolvePlayerTransform();
        if (player == null)
            return;

        if (_phase == Act2Phase.Road && tankTarget != null && HorizontalDistance(player.position, tankTarget.position) <= TankReachDistanceMeters)
        {
            SetPhase(Act2Phase.Post2);
        }
        else if (_phase == Act2Phase.Post2 && post2Target != null && HorizontalDistance(player.position, post2Target.position) <= Post2ReachDistanceMeters)
        {
            if (map != null) map.RevealMarker("Range Post 2");
            SetPhase(Act2Phase.GetWeapon);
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
        GameStateManager state = GameStateManager.Instance;
        ObjectiveBeam.Clear();

        switch (phase)
        {
            case Act2Phase.Road:
                _gameplayHint?.Show("Next: pass the wrecked tank and find Range Post 2 for the Crossbow, Crossbow Bolts and Lighter.");
                if (objectives != null)
                    objectives.SetAll("Objective: Follow the road to the wrecked tank", "Status: Map read; survival drain started", "Then reach Range Post 2 for the Crossbow, Bolts and Lighter");
                if (map != null && tankTarget != null) map.SetMapObjective(tankTarget, "Wrecked Tank");
                ObjectiveBeam.Show(tankTarget, label: "Wrecked Tank");
                break;
            case Act2Phase.Post2:
                _gameplayHint?.Show("The road is blocked. Range Post 2 has the Crossbow, Crossbow Bolts and Lighter.");
                if (objectives != null)
                    objectives.SetAll("Objective: Reach Range Post 2", "Status: Tank reached", "Get the Crossbow, Bolts and Lighter at Range Post 2");
                if (map != null && post2Target != null) map.SetMapObjective(post2Target, "Range Post 2");
                ObjectiveBeam.Show(post2Target, label: "Range Post 2");
                break;
            case Act2Phase.GetWeapon:
                _gameplayHint?.Show("Press E to open the crate. Take the Crossbow, Crossbow Bolts and Lighter.");
                if (objectives != null)
                    objectives.SetAll("Objective: Take the Crossbow, Bolts and Lighter", "Status: Range Post 2 reached", "E - Open crate; E - Take Crossbow, Crossbow Bolts and Lighter");
                if (map != null && crateTarget != null) map.SetMapObjective(crateTarget, "Supply Crate");
                ObjectiveBeam.Show(crateTarget, label: "Supply Crate");
                break;
            case Act2Phase.Done:
                CompleteAct();
                break;
        }
    }

    private void HandleDeath()
    {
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
        if (_phase == Act2Phase.GetWeapon && hasCrossbow && hasBolts && hasLighter)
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
