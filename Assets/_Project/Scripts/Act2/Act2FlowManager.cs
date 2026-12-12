using System.Collections;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(50)]
public class Act2FlowManager : MonoBehaviour
{
    private enum Act2Phase
    {
        FindBattery,
        PowerBuilding,
        EnterUniversity,
        ExploreUniversity,
        Complete
    }

    [SerializeField] private ObjectiveManager objectives;
    [SerializeField] private MapUI map;
    [SerializeField] private CompassHUD compass;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private PlayerVitals vitals;
    [SerializeField] private StarterAssetsInputs inputs;
    [SerializeField] private PowerBox powerBox;
    [SerializeField] private UniversityEntrance entrance;
    [SerializeField] private CommsControlTerminal comms;
    [SerializeField] private Transform batteryTarget;
    [SerializeField] private Transform powerBoxTarget;
    [SerializeField] private Transform entranceTarget;
    [SerializeField] private Transform commsTarget;
    [SerializeField] private Transform crashTarget;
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
    private bool _commsDone;
    private Act2Phase _phase;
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
        if (powerBox != null)
            powerBox.onPowerRestored.AddListener(HandlePowerRestored);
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
        if (powerBox != null)
            powerBox.onPowerRestored.RemoveListener(HandlePowerRestored);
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

        GameStateManager state = GameStateManager.Instance;
        if ((state != null && state.Act2PowerRestored) || (powerBox != null && powerBox.IsPowered))
            SetPhase(Act2Phase.EnterUniversity);
        else if (inventory != null && inventory.GetCount("Power Battery") > 0)
            SetPhase(Act2Phase.PowerBuilding);
        else
            SetPhase(Act2Phase.FindBattery);

        SetLookEnabled(true);
    }

    private void Update()
    {
        if (!_ending && _phase == Act2Phase.EnterUniversity && entrance != null && inventory != null
            && entrance.transform.InverseTransformPoint(inventory.transform.position).z >= 49f)
            SetPhase(Act2Phase.ExploreUniversity);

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
        if (_phase != Act2Phase.FindBattery || objectives == null)
            return;

        SetPhase(Act2Phase.FindBattery);
    }

    private void HandlePowerRestored()
    {
        if (!_commsDone)
            SetPhase(Act2Phase.EnterUniversity);
    }

    private void HandleComms()
    {
        if (_commsDone)
            return;

        _commsDone = true;
        _phase = Act2Phase.Complete;
        if (map != null)
            map.SetMapObjective(crashTarget, "Crash Site");
        ObjectiveBeam.Show(crashTarget, label: "Crash Site");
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
        if (_phase != Act2Phase.FindBattery || inventory == null)
            return;
        if (inventory.GetCount("Power Battery") > 0)
            SetPhase(Act2Phase.PowerBuilding);
    }

    private void SetPhase(Act2Phase phase)
    {
        _phase = phase;
        switch (phase)
        {
            case Act2Phase.FindBattery:
                if (objectives != null)
                    objectives.SetAll("Objective: Find a Power Battery", "Status: The University entrance has no power", "Check Maintenance Shed 1");
                if (map != null) map.SetMapObjective(batteryTarget, "Power Battery");
                ObjectiveBeam.Show(batteryTarget, label: "Power Battery");
                break;
            case Act2Phase.PowerBuilding:
                if (objectives != null)
                    objectives.SetAll("Objective: Power the University", "Status: Power Battery acquired", "Install it in the Power Box beside the entrance");
                if (map != null) map.SetMapObjective(powerBoxTarget, "Power Box");
                ObjectiveBeam.Show(powerBoxTarget, label: "Power Box");
                break;
            case Act2Phase.EnterUniversity:
                if (objectives != null)
                    objectives.SetAll("Objective: Enter the University", "Status: Emergency power online", "The main entrance is unlocked");
                if (map != null) map.SetMapObjective(entranceTarget, "University Entrance");
                ObjectiveBeam.Show(entranceTarget, label: "University Entrance");
                break;
            case Act2Phase.ExploreUniversity:
                if (objectives != null)
                    objectives.SetAll("Objective: Locate the Comms Room", "Status: Inside the University", "Follow the north corridor");
                if (map != null) map.SetMapObjective(commsTarget, "Comms Room");
                ObjectiveBeam.Show(commsTarget, label: "Comms Room");
                break;
        }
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
