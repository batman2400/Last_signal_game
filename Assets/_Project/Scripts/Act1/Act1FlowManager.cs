using System.Collections;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Act1FlowManager : MonoBehaviour
{
    private enum Phase
    {
        Intro,
        Loot,
        Craft,
        ReadMap,
        Survive,
        Camp,
        Done
    }

    [SerializeField] private IntroTreeFall intro;
    [SerializeField] private PlayerInjuryStatus injury;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private ObjectiveManager objectives;
    [SerializeField] private ReadableItemUI readable;
    [SerializeField] private MapUI map;
    [SerializeField] private PlayerVitals vitals;
    [SerializeField] private ForestAnimalAI animal;
    [SerializeField] private DayNightController dayNight;
    [SerializeField] private CampfireSpot campfire;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private DamageVignette vignette;
    [SerializeField] private StarterAssetsInputs inputs;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject deathPanel;
    [SerializeField] private GameObject trapPanel;
    [SerializeField] private GameObject completePanel;
    [SerializeField] private TMP_Text deathText;
    [SerializeField] private TMP_Text trapText;
    [SerializeField] private TMP_Text completeHint;

    public static Act1FlowManager Instance { get; private set; }

    public static bool BlocksGameplay =>
        Instance != null && (Instance._paused || Instance._complete || Instance._ending || (Instance.inventory != null && Instance.inventory.IsOpen));

    public static bool IsReading =>
        Instance != null && Instance.readable != null && Instance.readable.IsOpen;

    public static bool MapIsOpen =>
        Instance != null && Instance.map != null && Instance.map.IsOpen;

    private Phase _phase = Phase.Intro;
    private bool _paused;
    private bool _complete;
    private bool _ending;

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
        if (intro != null)
        {
            intro.onLanded.AddListener(HandleLanded);
            intro.onUnbuckled.AddListener(HandleUnbuckled);
        }

        if (readable != null)
            readable.onBookRead.AddListener(HandleBook);
        if (map != null)
            map.onMapRead.AddListener(HandleMap);
        if (animal != null)
            animal.onAnimalHunted.AddListener(HandleHunted);
        if (campfire != null)
            campfire.onCampfireLit.AddListener(HandleCampfire);
        if (dayNight != null)
            dayNight.onNightFallen.AddListener(HandleNight);
        if (vitals != null)
            vitals.onDied.AddListener(HandleDeath);
        if (injury != null)
            injury.OnSplintCrafted += HandleSplint;
        if (inventory != null)
            inventory.OnInventoryChanged += HandleInventory;
    }

    private void OnDisable()
    {
        if (intro != null)
        {
            intro.onLanded.RemoveListener(HandleLanded);
            intro.onUnbuckled.RemoveListener(HandleUnbuckled);
        }

        if (readable != null)
            readable.onBookRead.RemoveListener(HandleBook);
        if (map != null)
            map.onMapRead.RemoveListener(HandleMap);
        if (animal != null)
            animal.onAnimalHunted.RemoveListener(HandleHunted);
        if (campfire != null)
            campfire.onCampfireLit.RemoveListener(HandleCampfire);
        if (dayNight != null)
            dayNight.onNightFallen.RemoveListener(HandleNight);
        if (vitals != null)
            vitals.onDied.RemoveListener(HandleDeath);
        if (injury != null)
            injury.OnSplintCrafted -= HandleSplint;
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
        if (pausePanel != null) pausePanel.SetActive(false);
        if (deathPanel != null) deathPanel.SetActive(false);
        if (trapPanel != null) trapPanel.SetActive(false);
        if (completePanel != null) completePanel.SetActive(false);
        SetLookEnabled(true);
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
            else if (keyboard.nKey.wasPressedThisFrame)
                TryAct2();
            return;
        }

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (readable != null && readable.IsOpen)
            {
                readable.Close();
                return;
            }

            if (map != null && map.IsOpen)
            {
                map.Close();
                return;
            }

            if (inventory != null && inventory.IsOpen)
            {
                inventory.ClosePanel();
                return;
            }

            TogglePause();
            return;
        }

        if (!_paused)
            return;

        if (keyboard.rKey.wasPressedThisFrame)
            RestartAct();
        else if (keyboard.qKey.wasPressedThisFrame)
            QuitGame();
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

    public void FailAndReload(string message, bool trap)
    {
        if (_ending)
            return;

        _ending = true;
        _paused = false;
        Time.timeScale = 0f;
        SetLookEnabled(false);

        var controller = FindAnyObjectByType<FirstPersonController>();
        if (controller != null)
            controller.enabled = false;

        if (trap)
        {
            if (trapPanel != null)
                trapPanel.SetActive(true);
            if (trapText != null)
                trapText.text = message;
            if (sfx != null)
                sfx.PlayTrap();
        }
        else
        {
            if (deathPanel != null)
                deathPanel.SetActive(true);
            if (deathText != null)
                deathText.text = message;
        }

        if (vignette != null)
            vignette.Pulse();

        StartCoroutine(ReloadAfter(1.5f));
    }

    private void TogglePause()
    {
        _paused = !_paused;
        if (pausePanel != null)
            pausePanel.SetActive(_paused);

        Time.timeScale = _paused ? 0f : 1f;
        SetLookEnabled(!_paused);
    }

    private void HandleUnbuckled()
    {
        if (objectives == null)
            return;

        objectives.SetAll(
            "Objective: Brace for the fall",
            "Status: Unbuckled",
            string.Empty);
    }

    private void HandleLanded()
    {
        _phase = Phase.Loot;
        if (objectives == null)
            return;

        objectives.SetAll(
            "Objective: Search the nearby Guard Post for supplies",
            "Status: Broken Arm (Sprint Disabled)",
            string.Empty);
    }

    private void HandleBook()
    {
        _phase = Phase.Craft;
        if (objectives == null)
            return;

        objectives.SetAll(
            "Objective: Find 1 Stick and 1 Vine nearby to craft an Arm Splint",
            "Status: Broken Arm (Sprint Disabled)",
            string.Empty);
    }

    private void HandleSplint()
    {
        _phase = Phase.ReadMap;
        if (vignette != null)
            vignette.ClearInjury();
        if (sfx != null)
            sfx.PlaySplint();
        if (objectives == null)
            return;

        objectives.SetAll(
            "Objective: Press M to read the Map",
            "Status: Healthy (Arm Splint Applied)",
            string.Empty);
    }

    private void HandleMap()
    {
        _phase = Phase.Survive;
        if (vitals != null)
            vitals.BeginSurvivalDrain();
        GameStateManager.Instance?.MarkSurvivalDrainStarted();
        if (objectives == null)
            return;

        objectives.SetAll(
            "Objective: Use the Map to find Canned Rations and hunt 1 animal before nightfall",
            "Status: Health and stamina are draining",
            "1 Painkillers  2 Water  3 Chocolates  4 Rations");
    }

    private void HandleHunted()
    {
        _phase = Phase.Camp;
        if (dayNight != null)
            dayNight.NotifyAnimalHunted();
        if (campfire != null)
            campfire.NotifyHunted();
        if (objectives == null)
            return;

        objectives.SetAll(
            "Objective: Reach the Army Camp and light a campfire with 3 Sticks",
            "Status: Night is falling",
            "Stay out of the trap pits");
    }

    private void HandleNight()
    {
        if (_phase == Phase.Done || objectives == null || _phase == Phase.Camp)
            return;

        objectives.SetHint("Night has fallen. Hunt, then reach the Army Camp.");
    }

    private void HandleCampfire()
    {
        _phase = Phase.Done;
        _complete = true;
        var state = GameStateManager.Instance;
        if (state != null)
        {
            state.GrantGear("Map");
            state.GrantGear("Compass");
            state.MarkSurvivalDrainStarted();
        }

        Time.timeScale = 0f;
        if (completePanel != null)
            completePanel.SetActive(true);
        if (completeHint != null)
            completeHint.text = "R  Replay Act 1\nN  Act 2";
        SetLookEnabled(false);
        if (objectives != null)
        {
            objectives.SetAll(
                "Objective: Act 1 complete",
                "Status: Survived the first night",
                "R replay, N for Act 2");
        }
    }

    private void HandleDeath()
    {
        FailAndReload("You Died", false);
    }

    private void HandleInventory()
    {
        if (_phase != Phase.Craft || objectives == null || inventory == null)
            return;
        if (injury != null && !injury.IsInjured)
            return;

        bool ready = inventory.GetCount("Stick") >= 1 && inventory.GetCount("Vine") >= 1;
        objectives.SetHint(ready ? "Press C to craft Arm Splint" : string.Empty);
    }

    private IEnumerator ReloadAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void RestartAct()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void TryAct2()
    {
        var state = GameStateManager.Instance;
        if (state != null)
        {
            state.GrantGear("Map");
            state.GrantGear("Compass");
            state.MarkSurvivalDrainStarted();
            if (state.LoadByName(GameStateManager.Act2Scene))
                return;
        }
        else if (Application.CanStreamedLevelBeLoaded(GameStateManager.Act2Scene))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameStateManager.Act2Scene);
            return;
        }

        if (completeHint != null)
            completeHint.text = "Act 2 is not in Build Settings.\nR  Replay Act 1";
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
