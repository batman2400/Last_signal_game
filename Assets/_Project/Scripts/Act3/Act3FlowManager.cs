using System.Collections;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(50)]
public class Act3FlowManager : MonoBehaviour
{
    private enum Phase
    {
        CrashAndBury,
        FindPilot,
        CutsceneAmbush,
        FleeLeash,
        GearUp,
        Counterattack,
        Complete
    }

    [SerializeField] private ObjectiveManager objectives;
    [SerializeField] private MapUI map;
    [SerializeField] private CompassHUD compass;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private PlayerVitals vitals;
    [SerializeField] private StarterAssetsInputs inputs;
    [SerializeField] private FirstPersonController fpc;
    [SerializeField] private CutsceneSequenceController cutscene;
    [SerializeField] private BurialSite burialSite;
    [SerializeField] private LadyCaptainNPC ladyCaptain;
    [SerializeField] private Transform campOrigin;
    [SerializeField] private Transform campPlayerSpot;
    [SerializeField] private Transform weaponCacheTarget;
    [SerializeField] private Transform cannibalCampTarget;
    [SerializeField] private Light sunLight;
    [SerializeField] private GameObject campfireFlame;
    [SerializeField] private Light campfireLight;
    [SerializeField] private ParticleSystem campfireEmbers;
    [SerializeField] private CannibalAI[] cannibals;
    [SerializeField] private DamageVignette vignette;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private float fleeCheckDistance = 36f;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject deathPanel;
    [SerializeField] private GameObject completePanel;
    [SerializeField] private TMP_Text completeHint;
    [SerializeField] private TMP_Text deathText;
    [SerializeField] private GameObject subtitlePanel;
    [SerializeField] private TMP_Text subtitleText;

    public UnityEvent onAmbushStarted = new UnityEvent();

    public static Act3FlowManager Instance { get; private set; }

    public static bool BlocksGameplay =>
        Instance != null && (Instance._paused || Instance._complete || Instance._ending || (Instance.cutscene != null && Instance.cutscene.IsPlaying));

    public static bool BlocksMap =>
        Instance != null && (Instance._paused || Instance._ending || (Instance.cutscene != null && Instance.cutscene.IsPlaying));

    public static bool MapIsOpen =>
        Instance != null && Instance.map != null && Instance.map.IsOpen;

    public bool IsGraveDug => burialSite != null && burialSite.IsDug;

    private Phase _phase = Phase.CrashAndBury;
    private bool _paused;
    private bool _complete;
    private bool _ending;
    private bool _boltsSeeded;
    private int _cannibalsKilled;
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
        if (burialSite != null)
            burialSite.onGraveDug.AddListener(HandleGraveDug);
        if (vitals != null)
            vitals.onDied.AddListener(HandleDeath);
        if (inventory != null)
            inventory.OnInventoryChanged += HandleInventory;

        if (cannibals != null)
        {
            for (int i = 0; i < cannibals.Length; i++)
            {
                if (cannibals[i] == null)
                    continue;
                cannibals[i].onDied.AddListener(HandleCannibalDied);
                cannibals[i].onLeashReset.AddListener(HandleCannibalLeashReset);
            }
        }
    }

    private void OnDisable()
    {
        if (burialSite != null)
            burialSite.onGraveDug.RemoveListener(HandleGraveDug);
        if (vitals != null)
            vitals.onDied.RemoveListener(HandleDeath);
        if (inventory != null)
            inventory.OnInventoryChanged -= HandleInventory;

        if (cannibals != null)
        {
            for (int i = 0; i < cannibals.Length; i++)
            {
                if (cannibals[i] == null)
                    continue;
                cannibals[i].onDied.RemoveListener(HandleCannibalDied);
                cannibals[i].onLeashReset.RemoveListener(HandleCannibalLeashReset);
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (deathPanel != null) deathPanel.SetActive(false);
        if (completePanel != null) completePanel.SetActive(false);
        if (subtitlePanel != null) subtitlePanel.SetActive(false);
        if (campfireFlame != null) campfireFlame.SetActive(false);

        ApplyDuskLighting();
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
                "Objective: Search the crash zone, find the Shovel, and bury your parents",
                "Status: Followed coordinates to the main crash site",
                "M  Map   F/L  Flashlight");
        }

        SetObjectiveTarget(burialSite != null ? burialSite.transform : null, "Crash Site");

        SetLookEnabled(true);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || _ending)
            return;

        if (_phase == Phase.FleeLeash && campOrigin != null && fpc != null)
        {
            Vector3 a = fpc.transform.position;
            Vector3 b = campOrigin.position;
            a.y = 0f;
            b.y = 0f;
            if (Vector3.Distance(a, b) >= fleeCheckDistance)
                EnterGearUpPhase();
        }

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
                TryAct4();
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

        if (cutscene != null && cutscene.IsPlaying)
            return;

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

    public void SetLookEnabled(bool enabled)
    {
        bool allow = enabled && !_paused && !_complete && !_ending && (cutscene == null || !cutscene.IsPlaying);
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

    public void PlayGraveSequence(System.Action onFinished)
    {
        if (cutscene == null)
        {
            onFinished?.Invoke();
            return;
        }

        var beats = new[]
        {
            new CutsceneSequenceController.Beat
            {
                Subtitle = "You kneel beside the wreckage and dig a grave in the cold soil.",
                Duration = 2.2f,
                FadeToBlack = true,
                FadeFromBlack = true,
                OnEnter = () =>
                {
                    if (burialSite != null)
                        burialSite.RevealDugVisual();
                }
            },
            new CutsceneSequenceController.Beat
            {
                Subtitle = "Rest in peace. Someone else may still be alive near the eastern fuselage...",
                Duration = 2.0f,
                FadeToBlack = false,
                FadeFromBlack = false
            }
        };

        cutscene.Play(beats, () =>
        {
            SetLookEnabled(true);
            onFinished?.Invoke();
        });
    }

    public void TryStartCampAndAmbush()
    {
        if (_phase != Phase.FindPilot)
        {
            ShowSubtitle("Bury your parents at the crash zone first.");
            return;
        }

        if (!IsGraveDug)
            return;

        _phase = Phase.CutsceneAmbush;
        if (cutscene == null)
        {
            ApplyNightAmbushState();
            BeginAmbushGameplay();
            return;
        }

        var beats = new[]
        {
            new CutsceneSequenceController.Beat
            {
                Subtitle = "Night falls. You and Captain Elena build a small fire to share your remaining rations.",
                Duration = 2.6f,
                FadeToBlack = true,
                FadeFromBlack = true,
                OnEnter = ApplyNightCampState
            },
            new CutsceneSequenceController.Beat
            {
                Subtitle = "In the quiet firelight, she loosens her flight jacket and leans close for warmth...",
                Duration = 2.6f,
                FadeToBlack = false,
                FadeFromBlack = false
            },
            new CutsceneSequenceController.Beat
            {
                Subtitle = "A sudden crack in the dark! An arrow strikes Captain Elena — Cannibals ambush the camp!",
                Duration = 2.2f,
                FadeToBlack = false,
                FadeFromBlack = false,
                OnEnter = ApplyNightAmbushState
            }
        };

        cutscene.Play(beats, BeginAmbushGameplay);
    }

    private void ApplyNightCampState()
    {
        ApplyNightLighting();
        if (campfireFlame != null) campfireFlame.SetActive(true);
        if (campfireLight != null) campfireLight.enabled = true;
        if (campfireEmbers != null) campfireEmbers.Play(true);
        if (sfx != null) sfx.PlayCampfire();

        if (ladyCaptain != null)
            ladyCaptain.MoveToCamp();

        if (fpc != null && campPlayerSpot != null)
        {
            var cc = fpc.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            fpc.transform.SetPositionAndRotation(campPlayerSpot.position, campPlayerSpot.rotation);
            if (cc != null) cc.enabled = true;
        }
    }

    private void ApplyNightAmbushState()
    {
        ApplyNightCampState();
        if (ladyCaptain != null)
            ladyCaptain.TriggerArrowCollapse();
        if (vignette != null)
            vignette.Pulse();
        if (sfx != null)
        {
            sfx.PlayArrowWhoosh();
            sfx.PlayCannibalAlert();
        }
    }

    private void BeginAmbushGameplay()
    {
        _phase = Phase.FleeLeash;
        if (map != null)
            map.RevealMarker("Ranger Weapon Cache");
        SetObjectiveTarget(campOrigin, "Basketball Court");

        if (cannibals != null)
        {
            for (int i = 0; i < cannibals.Length; i++)
            {
                if (cannibals[i] != null)
                    cannibals[i].ActivateAmbush();
            }
        }

        onAmbushStarted?.Invoke();
        SetLookEnabled(true);

        if (objectives != null)
        {
            objectives.SetAll(
                "Objective: Flee west into the dark until the Cannibals break pursuit!",
                "Status: Ambush! You are unarmed — Sprint past their chase leash",
                "Check Map (M) for the Ranger Weapon Cache");
        }
    }

    private void HandleGraveDug()
    {
        if (_phase != Phase.CrashAndBury)
            return;

        _phase = Phase.FindPilot;
        if (map != null)
            map.RevealMarker("Lady Captain");
        SetObjectiveTarget(ladyCaptain != null ? ladyCaptain.transform : null, "Lady Captain");
        if (objectives != null)
        {
            objectives.SetAll(
                "Objective: Search the eastern wreckage for the surviving Lady Captain",
                "Status: Parents laid to rest",
                "Follow the eastern crash trail");
        }
    }

    private void HandleCannibalLeashReset()
    {
        if (_phase == Phase.FleeLeash)
        {
            ShowSubtitle("The cannibals broke off the chase! Gear up at the Ranger Weapon Cache.");
            EnterGearUpPhase();
        }
    }

    private void EnterGearUpPhase()
    {
        if (_phase != Phase.FleeLeash)
            return;

        _phase = Phase.GearUp;
        if (HasWeaponsForCounterattack())
        {
            EnterCounterattackPhase();
            return;
        }

        if (objectives != null)
        {
            objectives.SetAll(
                "Objective: Collect the Crossbow & Machete at the Ranger Weapon Cache",
                "Status: Pursuers broke off at their camp leash",
                "Follow Map (M) west to the lantern shelter");
        }
        SetObjectiveTarget(weaponCacheTarget, "Range Post supplies");
    }

    private void EnterCounterattackPhase()
    {
        _phase = Phase.Counterattack;
        SetObjectiveTarget(cannibalCampTarget != null ? cannibalCampTarget : campOrigin, "Cannibal ambush site");
        UpdateCounterattackObjective();
    }

    private void SetObjectiveTarget(Transform target, string label)
    {
        if (map != null && target != null)
            map.SetMapObjective(target, label);
        ObjectiveBeam.Show(target, label: label);
    }

    private void HandleInventory()
    {
        if (inventory == null)
            return;

        if (!_boltsSeeded && inventory.GetCount("Crossbow") > 0)
        {
            _boltsSeeded = true;
            int boltCount = inventory.GetCount("Crossbow Bolts");
            if (boltCount < 10)
                inventory.AddItem("Crossbow Bolts", 10 - boltCount);
        }

        if (_phase == Phase.CrashAndBury && inventory.GetCount("Shovel") > 0 && objectives != null)
            objectives.SetHint("Press E at your parents' bodies to dig the grave");

        if ((_phase == Phase.FleeLeash || _phase == Phase.GearUp) && HasWeaponsForCounterattack())
            EnterCounterattackPhase();
    }

    private bool HasWeaponsForCounterattack()
    {
        return inventory != null
            && (inventory.GetCount("Crossbow") > 0 || inventory.GetCount("Machete") > 0);
    }

    private void HandleCannibalDied()
    {
        _cannibalsKilled++;
        int total = cannibals != null ? cannibals.Length : 3;
        if (_cannibalsKilled >= total)
        {
            GameStateManager.Instance?.MarkAmbushCleared();
            CompleteAct();
            return;
        }

        if (_phase == Phase.FleeLeash || _phase == Phase.GearUp)
            _phase = Phase.Counterattack;

        UpdateCounterattackObjective();
    }

    private void UpdateCounterattackObjective()
    {
        if (objectives == null)
            return;

        int total = cannibals != null ? cannibals.Length : 3;
        objectives.SetAll(
            $"Objective: Return to the camp and eliminate the Cannibal pack ({_cannibalsKilled}/{total})",
            "Status: Armed with Crossbow & Machete",
            "5 Machete  6 Crossbow  LMB Attack");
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

        if (fpc != null)
            fpc.enabled = false;

        StartCoroutine(ReloadAfter(1.6f));
    }

    private void CompleteAct()
    {
        if (_ending || _complete)
            return;

        _phase = Phase.Complete;
        _complete = true;
        ObjectiveBeam.Clear();
        _paused = false;
        if (pausePanel != null)
            pausePanel.SetActive(false);

        var state = GameStateManager.Instance;
        if (state != null)
        {
            state.GrantGear("Map");
            state.GrantGear("Compass");
            state.GrantGear("Machete");
            state.GrantGear("Crossbow");
            state.MarkSurvivalDrainStarted();
        }

        Time.timeScale = 0f;
        if (completePanel != null)
            completePanel.SetActive(true);
        if (map != null && map.IsOpen)
            map.BringToFront();
        if (completeHint != null)
            completeHint.text = "R  Replay Act 3\nN  Act 4";
        SetLookEnabled(false);
        if (objectives != null)
        {
            objectives.SetAll(
                "Objective: Act 3 complete",
                "Status: Cannibal pack eliminated",
                "R replay, N for Act 4");
        }
    }

    private void SeedCarryover()
    {
        var state = GameStateManager.Instance;
        if (state != null)
        {
            state.GrantGear("Map");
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

    private void ApplyDuskLighting()
    {
        if (sunLight != null)
        {
            sunLight.transform.rotation = Quaternion.Euler(22f, 35f, 0f);
            sunLight.color = new Color(0.95f, 0.7f, 0.48f);
            sunLight.intensity = 0.9f;
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.24f, 0.22f, 0.2f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0085f;
        RenderSettings.fogColor = new Color(0.35f, 0.3f, 0.28f);
    }

    private void ApplyNightLighting()
    {
        if (sunLight != null)
        {
            sunLight.transform.rotation = Quaternion.Euler(165f, 35f, 0f);
            sunLight.color = new Color(0.35f, 0.45f, 0.72f);
            sunLight.intensity = 0.14f;
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.05f, 0.065f, 0.11f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.014f;
        RenderSettings.fogColor = new Color(0.04f, 0.055f, 0.09f);
    }

    private void TogglePause()
    {
        _paused = !_paused;
        if (pausePanel != null)
            pausePanel.SetActive(_paused);
        Time.timeScale = _paused ? 0f : 1f;
        SetLookEnabled(!_paused);
    }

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
        Time.timeScale = 1f;
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.RestartCurrentAct();
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    private void TryAct4()
    {
        var state = GameStateManager.Instance;
        if (state != null && state.LoadByName(GameStateManager.Act4Scene))
            return;

        if (completeHint != null)
            completeHint.text = "Act 4 is not in Build Settings.\nR  Replay Act 3";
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
