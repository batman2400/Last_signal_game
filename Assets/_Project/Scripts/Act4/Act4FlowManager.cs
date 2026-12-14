using System.Collections;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(50)]
public class Act4FlowManager : MonoBehaviour
{
    private enum Phase
    {
        GearUpArmory,
        PushToUniversity,
        BossEncounter,
        FinalTransmission,
        Victory
    }

    [SerializeField] private ObjectiveManager objectives;
    [SerializeField] private MapUI map;
    [SerializeField] private CompassHUD compass;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private PlayerVitals vitals;
    [SerializeField] private StarterAssetsInputs inputs;
    [SerializeField] private FirstPersonController fpc;
    [SerializeField] private CutsceneSequenceController cutscene;
    [SerializeField] private WeaponCenterArmory armory;
    [SerializeField] private Transform armoryGate;
    [SerializeField] private MutilatedBearBossAI boss;
    [SerializeField] private Transform universityTarget;
    [SerializeField] private Transform bossTarget;
    [SerializeField] private Transform commsTarget;
    [SerializeField] private Transform commsDoor;
    [SerializeField] private Light commsGuideLight;
    [SerializeField] private EndgameCommsTerminal commsTerminal;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject deathPanel;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private TMP_Text winHint;
    [SerializeField] private TMP_Text deathText;
    [SerializeField] private GameObject subtitlePanel;
    [SerializeField] private TMP_Text subtitleText;

    public static Act4FlowManager Instance { get; private set; }

    public static bool BlocksGameplay =>
        Instance != null && (Instance._paused || Instance._complete || Instance._ending || (Instance.cutscene != null && Instance.cutscene.IsPlaying));

    public static bool BlocksMap =>
        Instance != null && (Instance._paused || Instance._ending || (Instance.cutscene != null && Instance.cutscene.IsPlaying));

    public static bool MapIsOpen =>
        Instance != null && Instance.map != null && Instance.map.IsOpen;

    private Phase _phase = Phase.GearUpArmory;
    private readonly object _pauseKey = new object();
    private readonly object _endingKey = new object();
    private readonly object _completeKey = new object();
    private readonly object _lookKey = new object();
    private bool _paused;
    private bool _complete;
    private bool _ending;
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
        UIInputState.RegisterPauseHandler(this, CanOpenPause, TogglePause);
        if (armory != null)
            armory.onArmoryEquipped.AddListener(HandleArmoryEquipped);
        if (boss != null)
        {
            boss.onAggroStarted.AddListener(HandleBossAggro);
            boss.onBossDefeated.AddListener(HandleBossDefeated);
        }

        if (commsTerminal != null)
            commsTerminal.onSignalTransmitted.AddListener(HandleSignalTransmitted);
        if (vitals != null)
            vitals.onDied.AddListener(HandleDeath);
        if (inventory != null)
            inventory.OnInventoryChanged += HandleInventory;
    }

    private void OnDisable()
    {
        UIInputState.UnregisterPauseHandler(this);
        if (armory != null)
            armory.onArmoryEquipped.RemoveListener(HandleArmoryEquipped);
        if (boss != null)
        {
            boss.onAggroStarted.RemoveListener(HandleBossAggro);
            boss.onBossDefeated.RemoveListener(HandleBossDefeated);
        }

        if (commsTerminal != null)
            commsTerminal.onSignalTransmitted.RemoveListener(HandleSignalTransmitted);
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
        UIInputState.ResetForScene(inputs);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (deathPanel != null) deathPanel.SetActive(false);
        if (winPanel != null) winPanel.SetActive(false);
        if (subtitlePanel != null) subtitlePanel.SetActive(false);
        if (commsGuideLight != null) commsGuideLight.enabled = false;

        SeedCarryover();
        SetObjectiveTarget(armory != null ? armory.transform : null, "Weapon Storage");

        if (vitals != null)
            vitals.BeginSurvivalDrain();
        if (map != null)
            map.EnableMap();
        if (compass != null)
            compass.EnableCompass();

        UpdateArmoryObjective();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || _ending)
            return;

        if (_complete)
        {
            if (keyboard.rKey.wasPressedThisFrame)
                RestartAct();
            else if (keyboard.digit1Key.wasPressedThisFrame)
                StartNewGame();
            else if (keyboard.qKey.wasPressedThisFrame)
                QuitGame();
            return;
        }

        if (cutscene != null && cutscene.IsPlaying)
            return;

        if (_paused)
        {
            if (keyboard.rKey.wasPressedThisFrame)
                RestartAct();
            else if (keyboard.qKey.wasPressedThisFrame)
                QuitGame();
            return;
        }
    }

    public void SetLookEnabled(bool enabled)
    {
        bool allow = enabled && !_paused && !_complete && !_ending && (cutscene == null || !cutscene.IsPlaying);
        if (allow)
            UIInputState.Pop(_lookKey);
        else
            UIInputState.Push(_lookKey, null, pauseTime: false, dismissible: false);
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
            state.GrantGear("Map");
            state.GrantGear("Compass");
            state.GrantGear("Machete");
            state.GrantGear("Crossbow");
            state.MarkSurvivalDrainStarted();
            state.ApplyGearTo(inventory);
        }

        if (inventory == null)
            return;
        if (inventory.GetCount("Map") <= 0) inventory.AddItem("Map", 1);
        if (inventory.GetCount("Compass") <= 0) inventory.AddItem("Compass", 1);
        if (inventory.GetCount("Machete") <= 0) inventory.AddItem("Machete", 1);
        if (inventory.GetCount("Crossbow") <= 0) inventory.AddItem("Crossbow", 1);
        if (inventory.GetCount("Crossbow Bolts") < 12) inventory.AddItem("Crossbow Bolts", 12 - inventory.GetCount("Crossbow Bolts"));
    }

    private void HandleInventory()
    {
        if (_phase == Phase.GearUpArmory)
            UpdateArmoryObjective();
    }

    private void UpdateArmoryObjective()
    {
        if (objectives == null)
            return;

        string missing = armory != null ? armory.MissingSummary() : "Firearms, Tactical Suit, Grenades, Working Comms Device";
        objectives.SetAll(
            "Objective: Equip yourself inside the Weapon Center Armory",
            $"Status: Remaining — {missing}",
            "7 Rifle  8/RMB Grenades  M Map");
    }

    private void HandleArmoryEquipped()
    {
        if (_phase != Phase.GearUpArmory)
            return;

        _phase = Phase.PushToUniversity;
        SetObjectiveTarget(universityTarget, "University");
        if (armoryGate != null)
            armoryGate.gameObject.SetActive(false);
        if (sfx != null)
            sfx.PlayPowerUp();
        ShowSubtitle("Armory gate unlocked! Fight back toward the University Comms Center.");

        if (objectives != null)
        {
            objectives.SetAll(
                "Objective: Push north along the road back to the University",
                "Status: Armed with Rifle, Tactical Suit & Grenades",
                "Clear hostiles on your approach");
        }
    }

    private void HandleBossAggro()
    {
        if (_phase == Phase.BossEncounter || _phase == Phase.FinalTransmission || _phase == Phase.Victory)
            return;

        _phase = Phase.BossEncounter;
        SetObjectiveTarget(bossTarget != null ? bossTarget : (boss != null ? boss.transform : null), "Wendigo arena");
        if (objectives != null)
        {
            objectives.SetAll(
                "Objective: Defeat the Mutilated Bear guarding the University",
                "Status: Boss Encounter!",
                "Throw Grenades (Right Click / 8) to stagger the Bear for bonus damage");
        }
    }

    private void HandleBossDefeated()
    {
        if (_phase == Phase.FinalTransmission || _phase == Phase.Victory)
            return;

        _phase = Phase.FinalTransmission;
        SetObjectiveTarget(commsTarget, "Comms Room");
        if (commsDoor != null)
            commsDoor.gameObject.SetActive(false);
        if (commsGuideLight != null)
            commsGuideLight.enabled = true;
        if (map != null)
            map.RevealMarker("University Comms Center");
        ShowSubtitle("The Mutilated Bear is down! Head into the University Comms Center and transmit the rescue call.");

        if (objectives != null)
        {
            objectives.SetAll(
                "Objective: Install the Working Comms Device & transmit the Rescue Signal",
                "Status: Comms Center door unlocked",
                "Press E at the green Comms Console");
        }
    }

    private void HandleSignalTransmitted()
    {
        if (_phase == Phase.Victory)
            return;

        GameStateManager state = GameStateManager.Instance;
        if (state != null)
        {
            state.MarkSignalSent();
            state.UnlockWeaponStorage();
        }

        _phase = Phase.Victory;
        ObjectiveBeam.Clear();
        if (cutscene == null)
        {
            ShowVictoryPanel();
            return;
        }

        var beats = new[]
        {
            new CutsceneSequenceController.Beat
            {
                Subtitle = "Powering emergency uplink... Broadcasting distress beacon on Australian rescue frequency.",
                Duration = 2.2f,
                FadeToBlack = false,
                FadeFromBlack = false
            },
            new CutsceneSequenceController.Beat
            {
                Subtitle = "AUSTRALIAN GOVERNMENT RESCUE: \"Last Signal received! Evacuation helicopter inbound to your coordinates.\"",
                Duration = 2.8f,
                FadeToBlack = false,
                FadeFromBlack = false
            }
        };

        cutscene.Play(beats, ShowVictoryPanel, restoreControlOnEnd: false);
    }

    private void ShowVictoryPanel()
    {
        _complete = true;
        _paused = false;
        if (pausePanel != null)
            pausePanel.SetActive(false);

        UIInputState.Push(_completeKey, null, pauseTime: true, dismissible: false);
        if (winPanel != null)
            winPanel.SetActive(true);
        if (winHint != null)
            winHint.text = "Rescue Signal Received by the Australian Government\n\nR  Replay Act 4     1  New Game (Act 1)     Q  Quit";

        if (objectives != null)
        {
            objectives.SetAll(
                "Objective: Rescue Signal Transmitted",
                "Status: Extraction Inbound — You Survived",
                string.Empty);
        }
    }

    private void HandleDeath()
    {
        DeathRespawnManager manager = DeathRespawnManager.Instance;
        if (manager != null) { manager.ShowDeath("You Died"); return; }
        if (_ending || _complete)
            return;

        _ending = true;
        _paused = false;
        UIInputState.Push(_endingKey, null, pauseTime: true, dismissible: false);
        if (deathPanel != null)
            deathPanel.SetActive(true);
        if (deathText != null)
            deathText.text = "You Died";

        if (fpc != null)
            fpc.enabled = false;

        StartCoroutine(ReloadAfter(1.6f));
    }

    private void SetObjectiveTarget(Transform target, string label)
    {
        if (map != null && target != null)
            map.SetMapObjective(target, label);
        ObjectiveBeam.Show(target, label: label);
    }

    private void TogglePause()
    {
        _paused = !_paused;
        if (pausePanel != null)
            pausePanel.SetActive(_paused);
        if (_paused)
            UIInputState.Push(_pauseKey, TogglePause, pauseTime: true, dismissible: true, pauseMenu: true);
        else
            UIInputState.Pop(_pauseKey);
    }

    private bool CanOpenPause() => isActiveAndEnabled && !_paused && !_complete && !_ending
        && (cutscene == null || !cutscene.IsPlaying);

    private IEnumerator HideSubtitle(int token)
    {
        yield return new WaitForSeconds(6.5f);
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

    private void RestartAct()
    {
        UIInputState.Clear();
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.RestartCurrentAct();
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    private void StartNewGame()
    {
        UIInputState.Clear();
        var state = GameStateManager.Instance;
        if (state != null)
        {
            state.ResetProgress();
            if (state.LoadByName(GameStateManager.Act1Scene))
                return;
        }

        RestartAct();
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
