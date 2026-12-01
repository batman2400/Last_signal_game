using System.Collections;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(50)]
public class Act2FlowManager : MonoBehaviour
{
    [SerializeField] private ObjectiveManager objectives;
    [SerializeField] private MapUI map;
    [SerializeField] private CompassHUD compass;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private PlayerVitals vitals;
    [SerializeField] private StarterAssetsInputs inputs;
    [SerializeField] private GeneratorSystem generator;
    [SerializeField] private PowerSwitch powerSwitch;
    [SerializeField] private UniversityEntrance entrance;
    [SerializeField] private CommsControlTerminal comms;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject deathPanel;
    [SerializeField] private GameObject completePanel;
    [SerializeField] private TMP_Text completeHint;
    [SerializeField] private TMP_Text deathText;
    [SerializeField] private GameObject subtitlePanel;
    [SerializeField] private TMP_Text subtitleText;

    public static Act2FlowManager Instance { get; private set; }

    public static bool BlocksGameplay =>
        Instance != null && (Instance._paused || Instance._complete || Instance._ending);

    public static bool BlocksMap =>
        Instance != null && (Instance._paused || Instance._ending);

    public static bool MapIsOpen =>
        Instance != null && Instance.map != null && Instance.map.IsOpen;

    private bool _paused;
    private bool _complete;
    private bool _ending;
    private bool _doorNoted;
    private bool _generatorRunning;
    private bool _powered;
    private bool _commsDone;
    private int _subtitleToken;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnEnable()
    {
        if (generator != null)
            generator.onGeneratorFueled.AddListener(HandleGenerator);
        if (powerSwitch != null)
            powerSwitch.onPowerRestored.AddListener(HandlePower);
        if (entrance != null)
            entrance.onLockedAttempt.AddListener(HandleDoorLocked);
        if (comms != null)
            comms.onCommsInspected.AddListener(HandleComms);
        if (vitals != null)
            vitals.onDied.AddListener(HandleDeath);
        if (inventory != null)
            inventory.OnInventoryChanged += HandleInventory;
    }

    private void OnDisable()
    {
        if (generator != null)
            generator.onGeneratorFueled.RemoveListener(HandleGenerator);
        if (powerSwitch != null)
            powerSwitch.onPowerRestored.RemoveListener(HandlePower);
        if (entrance != null)
            entrance.onLockedAttempt.RemoveListener(HandleDoorLocked);
        if (comms != null)
            comms.onCommsInspected.RemoveListener(HandleComms);
        if (vitals != null)
            vitals.onDied.RemoveListener(HandleDeath);
        if (inventory != null)
            inventory.OnInventoryChanged -= HandleInventory;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        if (pausePanel != null)
            pausePanel.SetActive(false);
        if (deathPanel != null)
            deathPanel.SetActive(false);
        if (completePanel != null)
            completePanel.SetActive(false);
        if (subtitlePanel != null)
            subtitlePanel.SetActive(false);

        SeedCarryover();
        if (vitals != null)
            vitals.BeginSurvivalDrain();
        if (map != null)
            map.EnableMap();
        if (compass != null)
            compass.EnableCompass();

        if (objectives != null)
        {
            objectives.SetAll(
                "Objective: Follow the approach trail to the University",
                "Status: Map and Compass carried from the forest",
                "F / L flashlight");
        }

        SetLookEnabled(true);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || _ending)
            return;

        if (_complete)
        {
            if (map != null && map.IsOpen)
            {
                if (keyboard.escapeKey.wasPressedThisFrame)
                    map.Close();
                return;
            }

            if (keyboard.rKey.wasPressedThisFrame)
                RestartAct();
            else if (keyboard.nKey.wasPressedThisFrame)
                TryAct3();
            return;
        }

        if (_paused)
        {
            if (keyboard.rKey.wasPressedThisFrame)
                RestartAct();
            else if (keyboard.qKey.wasPressedThisFrame)
                QuitGame();
            else if (keyboard.escapeKey.wasPressedThisFrame)
                TogglePause();
            return;
        }

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (map != null && map.IsOpen)
            {
                map.Close();
                return;
            }

            TogglePause();
        }
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void SetLookEnabled(bool enabled)
    {
        bool allow = enabled && !_paused && !_complete && !_ending;
        if (inputs != null)
        {
            inputs.cursorInputForLook = allow;
            if (!allow)
            {
                inputs.look = Vector2.zero;
                inputs.move = Vector2.zero;
                inputs.jump = false;
                inputs.sprint = false;
            }
        }

        Cursor.lockState = allow ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !allow;
    }

    public void ShowSubtitle(string line)
    {
        if (subtitlePanel != null)
            subtitlePanel.SetActive(true);
        if (subtitleText != null)
            subtitleText.text = line ?? string.Empty;

        _subtitleToken++;
        if (isActiveAndEnabled && !string.IsNullOrEmpty(line))
            StartCoroutine(HideSubtitle(_subtitleToken));
    }

    private void SeedCarryover()
    {
        var state = GameStateManager.Instance;
        if (state != null)
        {
            if (!state.HasGear("Map"))
                state.GrantGear("Map");
            if (!state.HasGear("Compass"))
                state.GrantGear("Compass");
            state.MarkSurvivalDrainStarted();
            state.ApplyGearTo(inventory);
        }

        if (inventory == null)
            return;
        if (inventory.GetCount("Map") <= 0)
            inventory.AddItem("Map", 1);
        if (inventory.GetCount("Compass") <= 0)
            inventory.AddItem("Compass", 1);
    }

    private void HandleDoorLocked()
    {
        if (_doorNoted || _powered || _commsDone || objectives == null)
            return;

        _doorNoted = true;
        if (_generatorRunning || (generator != null && generator.IsRunning))
        {
            ShowSwitchObjective();
            return;
        }

        objectives.SetAll(
            "Objective: Find Fuel and start the Backup Generator",
            "Status: Door locked — Restore University power first",
            "Maintenance Shed is west of the courtyard");
    }

    private void HandleGenerator()
    {
        _generatorRunning = true;
        if (_powered || _commsDone)
            return;
        ShowSwitchObjective();
    }

    private void HandlePower()
    {
        _powered = true;
        if (_commsDone || objectives == null)
            return;

        objectives.SetAll(
            "Objective: Explore the University and locate the Communication Control Center",
            "Status: Emergency power online",
            "Head north through the lobby");
    }

    private void HandleComms()
    {
        if (_commsDone)
            return;

        _commsDone = true;
        if (objectives != null)
        {
            objectives.SetAll(
                "Objective: Crash site coordinates are on your Map",
                "Status: Comms array damaged",
                "M  Map");
        }

        StartCoroutine(ShowCompleteSoon());
    }

    private void HandleDeath()
    {
        if (_ending || _complete)
            return;

        _ending = true;
        _paused = false;
        Time.timeScale = 0f;
        if (deathPanel != null)
            deathPanel.SetActive(true);
        if (deathText != null)
            deathText.text = "You Died";
        SetLookEnabled(false);

        var controller = FindAnyObjectByType<FirstPersonController>();
        if (controller != null)
            controller.enabled = false;

        StartCoroutine(ReloadAfter(1.6f));
    }

    private void HandleInventory()
    {
        if (_powered || _generatorRunning || _commsDone || !_doorNoted || objectives == null || inventory == null)
            return;
        if (inventory.GetCount("Fuel Can") <= 0)
            return;

        objectives.SetHint("Press E on the Backup Generator");
    }

    private void ShowSwitchObjective()
    {
        if (objectives == null)
            return;

        objectives.SetAll(
            "Objective: Flip the Main Power Switch to energize the University",
            "Status: Backup generator running",
            "Breaker alcove is east of the entrance");
    }

    private void TogglePause()
    {
        _paused = !_paused;
        if (pausePanel != null)
            pausePanel.SetActive(_paused);
        Time.timeScale = _paused ? 0f : 1f;
        SetLookEnabled(!_paused);
    }

    private IEnumerator ShowCompleteSoon()
    {
        yield return new WaitForSecondsRealtime(2.2f);
        CompleteAct();
    }

    private IEnumerator HideSubtitle(int token)
    {
        yield return new WaitForSeconds(7f);
        if (token != _subtitleToken)
            yield break;
        if (subtitlePanel != null)
            subtitlePanel.SetActive(false);
    }

    private IEnumerator ReloadAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        RestartAct();
    }

    private void CompleteAct()
    {
        if (_ending || _complete)
            return;

        _complete = true;
        _paused = false;
        if (pausePanel != null)
            pausePanel.SetActive(false);
        Time.timeScale = 0f;
        if (completePanel != null)
            completePanel.SetActive(true);
        if (map != null && map.IsOpen)
            map.BringToFront();
        if (completeHint != null)
            completeHint.text = "R  Replay Act 2\nN  Act 3";
        SetLookEnabled(false);
        if (objectives != null)
        {
            objectives.SetAll(
                "Objective: Act 2 complete",
                "Status: Crash site coordinates acquired",
                "R replay, N for Act 3");
        }
    }

    private void RestartAct()
    {
        Time.timeScale = 1f;
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.RestartCurrentAct();
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    private void TryAct3()
    {
        var state = GameStateManager.Instance;
        if (state != null && state.LoadByName(GameStateManager.Act3Scene))
            return;

        if (completeHint != null)
            completeHint.text = "Act 3 is not in Build Settings.\nR  Replay Act 2";
    }
}
