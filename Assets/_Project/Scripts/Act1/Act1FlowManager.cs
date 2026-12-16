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
        ReadMap,
        Done
    }

    [SerializeField] private IntroTreeFall intro;
    [SerializeField] private PlayerInjuryStatus injury;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private ObjectiveManager objectives;
    [SerializeField] private MapUI map;
    [SerializeField] private PlayerVitals vitals;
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
    [SerializeField, Min(1f)] private float rangePostArrivalRadius = 5f;

    public static Act1FlowManager Instance { get; private set; }

    public static bool BlocksGameplay =>
        Instance != null && (Instance._paused || Instance._complete || Instance._ending || (Instance.inventory != null && Instance.inventory.IsOpen));

    public static bool MapIsOpen =>
        Instance != null && Instance.map != null && Instance.map.IsOpen;

    private Phase _phase = Phase.Intro;
    private bool _paused;
    private bool _complete;
    private bool _ending;
    private GameObject _rangePostBeacon;
    private Transform _rangePostTransform;
    private Transform _act2MapTarget;
    private SupplyCrate _supplyCrate;
    private GameplayHint _gameplayHint;
    private Transform _playerTransform;
    private bool _arrivedAtRangePost;
    private bool _landingDamageApplied;
    private bool _mapHintShown;
    private bool _compassHintShown;
    private bool _rangePost2GearHintShown;
    private readonly object _pauseKey = new object();
    private readonly object _endingKey = new object();
    private readonly object _lookKey = new object();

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
        if (intro != null)
        {
            intro.onLanded.AddListener(HandleLanded);
            intro.onUnbuckled.AddListener(HandleUnbuckled);
        }

        if (map != null)
            map.onMapRead.AddListener(HandleMap);
        if (vitals != null)
            vitals.onDied.AddListener(HandleDeath);
        if (inventory != null)
            inventory.OnInventoryChanged += HandleInventory;
        if (_supplyCrate != null)
            _supplyCrate.Opened += HandleCrateOpened;
    }

    private void OnDisable()
    {
        UIInputState.UnregisterPauseHandler(this);
        if (intro != null)
        {
            intro.onLanded.RemoveListener(HandleLanded);
            intro.onUnbuckled.RemoveListener(HandleUnbuckled);
        }

        if (map != null)
            map.onMapRead.RemoveListener(HandleMap);
        if (vitals != null)
            vitals.onDied.RemoveListener(HandleDeath);
        if (inventory != null)
            inventory.OnInventoryChanged -= HandleInventory;
        if (_supplyCrate != null)
            _supplyCrate.Opened -= HandleCrateOpened;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        UIInputState.ResetForScene(inputs);
        _gameplayHint = FindAnyObjectByType<GameplayHint>(FindObjectsInactive.Include);
        _playerTransform = inventory != null ? inventory.transform : FindAnyObjectByType<CharacterController>()?.transform;
        _mapHintShown = inventory != null && inventory.GetCount("Map") > 0;
        _compassHintShown = inventory != null && inventory.GetCount("Compass") > 0;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (deathPanel != null) deathPanel.SetActive(false);
        if (trapPanel != null) trapPanel.SetActive(false);
        if (completePanel != null) completePanel.SetActive(false);
        CacheRangePostBeacon();
        CacheMapObjectiveTargets();
        SetRangePostMarkerActive(false);
        ConfigureRangePostWallColliders();
        SetupRangePostSupplies();
        if (GameStateManager.Instance != null && GameStateManager.Instance.Act1Done)
        {
            _phase = Phase.Done;
            if (vitals != null)
                vitals.BeginSurvivalDrain();
            if (map != null)
                map.EnableMap();
            UnlockAct2Zones();
            var act2 = Act2IslandFlowManager.Instance != null
                ? Act2IslandFlowManager.Instance
                : FindAnyObjectByType<Act2IslandFlowManager>(FindObjectsInactive.Include);
            if (act2 != null)
            {
                act2.gameObject.SetActive(true);
                act2.enabled = true;
                act2.BeginAct2();
            }
            return;
        }
        if (_phase == Phase.Intro)
            ObjectiveBeam.Clear();
    }

    private void Update()
    {
        CheckRangePostArrival();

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
        if (allow)
            UIInputState.Pop(_lookKey);
        else
            UIInputState.Push(_lookKey, null, pauseTime: false, dismissible: false);
    }

    public void FailAndReload(string message, bool trap)
    {
        if (_ending)
            return;

        DeathRespawnManager respawn = DeathRespawnManager.Instance;
        if (respawn != null) { respawn.ShowDeath(trap ? "You fell into a trap" : message); return; }

        _ending = true;
        _paused = false;
        UIInputState.Push(_endingKey, null, pauseTime: true, dismissible: false);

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

        if (_paused)
            UIInputState.Push(_pauseKey, TogglePause, pauseTime: true, dismissible: true, pauseMenu: true);
        else
            UIInputState.Pop(_pauseKey);
    }

    private bool CanOpenPause() => isActiveAndEnabled && _phase != Phase.Done && !_paused && !_complete && !_ending;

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
        if (!_landingDamageApplied)
        {
            _landingDamageApplied = true;
            float healthBefore = vitals != null ? vitals.Health : -1f;
            float staminaBefore = vitals != null ? vitals.Stamina : -1f;
            if (vitals != null)
                vitals.SetHealthAndStaminaPercent(0.5f, 0.5f);
            string healthAfter = vitals != null ? vitals.Health.ToString("0.##") : "n/a";
            string staminaAfter = vitals != null ? vitals.Stamina.ToString("0.##") : "n/a";
            string healthFill = vitals != null ? vitals.HealthFillAmount.ToString("0.###") : "n/a";
            Debug.Log($"[Fall] health before/after {healthBefore:0.##}/{healthAfter}, stamina before/after {staminaBefore:0.##}/{staminaAfter}, vitals found {(vitals != null ? "yes" : "no")}, health fill {healthFill}");
        }
        _gameplayHint?.Show("You survived the fall. Health and stamina are at 50%. Find Painkillers, a Medkit or food to heal. Follow the trail to Range Post 1.");
        // Story adjusted: no stick/vine splint step. Player goes directly to Range Post 1.
        _phase = Phase.Loot;
        if (injury != null && injury.IsInjured)
            injury.ForceHeal();
        if (vignette != null)
            vignette.ClearInjury();
        SetRangePostMarkerActive(true);
        SetNextMapObjective(_rangePostTransform, "Range Post 1");
        if (objectives == null)
            return;

        objectives.SetAll(
            "Objective: Heal, then reach Range Post 1",
            "Status: Health 50% / Stamina 50% - find Painkillers, a Medkit or food",
            "Range Post 1 is ahead - get Map, Compass, Medkit, bandages and food");
    }

    // HandleSplint removed with splint phase.

    private void HandleMap()
    {
        if (_phase != Phase.ReadMap)
            return;

        _phase = Phase.Done;
        _gameplayHint?.Show("Next: Find Range Post 2 and take the Crossbow, Crossbow Bolts and Lighter.");
        if (vitals != null)
            vitals.BeginSurvivalDrain();
        GameStateManager.Instance?.MarkSurvivalDrainStarted();
        GameStateManager.Instance?.MarkAct1Done();
        UnlockAct2Zones();

        var act2 = Act2IslandFlowManager.Instance != null
            ? Act2IslandFlowManager.Instance
            : FindAnyObjectByType<Act2IslandFlowManager>(FindObjectsInactive.Include);
        if (act2 != null)
        {
            act2.gameObject.SetActive(true);
            act2.enabled = true;
            act2.BeginAct2();
            return;
        }

        if (_act2MapTarget != null)
            SetNextMapObjective(_act2MapTarget, "Range Post 2");
        else
        {
            if (map != null)
                map.ClearMapObjective();
            ObjectiveBeam.Clear();
        }
        if (objectives == null)
            return;

        objectives.SetAll(
            "Objective: Reach Range Post 2",
            "Status: Map read; survival drain started",
            "Crossbow, Bolts and Lighter are in the Range Post 2 crate");
    }

    private static void UnlockAct2Zones()
    {
        ZoneActivator[] activators = FindObjectsByType<ZoneActivator>(FindObjectsInactive.Include);
        for (int i = 0; i < activators.Length; i++)
        {
            if (activators[i] == null)
                continue;
            activators[i].SetStoryUnlocked("RangePost2", true);
        }
    }

    private void HandleDeath()
    {
        DeathRespawnManager manager = DeathRespawnManager.Instance;
        if (manager != null) { manager.ShowDeath("You Died"); return; }
        FailAndReload("You Died", false);
    }

    private void HandleInventory()
    {
        if (inventory != null && inventory.GetCount("Map") > 0 && !_mapHintShown)
        {
            _mapHintShown = true;
            _gameplayHint?.Show("Press M or Tab to read the map.");
        }
        if (inventory != null && inventory.GetCount("Compass") > 0 && !_compassHintShown)
        {
            _compassHintShown = true;
            _gameplayHint?.Show("The compass shows north.");
        }
        if (!_rangePost2GearHintShown && inventory != null
            && inventory.GetCount("Map") > 0 && inventory.GetCount("Compass") > 0)
        {
            _rangePost2GearHintShown = true;
            _gameplayHint?.Show("Next: find the Crossbow, Crossbow Bolts and Lighter at Range Post 2.");
        }
        if (_phase == Phase.Loot)
            TryAdvanceLoot();
    }

    private void HandleCrateOpened()
    {
        TryAdvanceLoot();
    }

    private void TryAdvanceLoot()
    {
        if (_phase != Phase.Loot || !_arrivedAtRangePost || inventory == null
            || _supplyCrate == null || !_supplyCrate.IsOpen
            || inventory.GetCount("Map") <= 0 || inventory.GetCount("Compass") <= 0)
            return;

        _phase = Phase.ReadMap;
        if (objectives != null)
            objectives.SetAll("Objective: Read the Map", "Status: Map and Compass collected",
                "M - read map, then get the Crossbow, Bolts and Lighter at Range Post 2");
    }

    private IEnumerator ReloadAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        UIInputState.Clear();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void RestartAct()
    {
        UIInputState.Clear();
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
            UIInputState.Clear();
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

    private void CacheRangePostBeacon()
    {
        var post = GameObject.Find("RangePost1");
        if (post == null)
            post = GameObject.Find("PF_RangePost1");
        if (post == null)
            return;

        _rangePostTransform = post.transform;
        var beacon = FindChild(post.transform, "GuideBeacon");
        if (beacon == null)
            beacon = post.transform.Find("Model_Booth/RangePostMarkerLight");
        if (beacon != null)
            _rangePostBeacon = beacon.gameObject;
    }

    private void CacheMapObjectiveTargets()
    {
        _act2MapTarget = FindLocation("BlockedRoad", "PF_BlockedRoad");
    }

    private Transform FindLocation(string sceneName, string prefabName)
    {
        GameObject location = GameObject.Find(sceneName);
        if (location == null)
            location = GameObject.Find(prefabName);
        return location != null ? location.transform : null;
    }

    private void SetNextMapObjective(Transform target, string label)
    {
        if (map != null && target != null)
            map.SetMapObjective(target, label);
        ObjectiveBeam.Show(target, label: label);
    }

    private void SetRangePostMarkerActive(bool active)
    {
        // The shared objective beam replaces the old narrow local beacon.
        if (_rangePostBeacon != null)
            _rangePostBeacon.SetActive(false);
        if (_rangePostTransform == null)
            return;
        var light = _rangePostTransform.Find("Model_Booth/RangePostMarkerLight");
        if (light != null)
            light.gameObject.SetActive(active);
    }

    private void ConfigureRangePostWallColliders()
    {
        if (_rangePostTransform == null)
            CacheRangePostBeacon();
        if (_rangePostTransform == null)
            return;

        string[] wallNames = { "WallBack", "WallLeft", "WallRight", "WallFrontLeft", "WallFrontRight" };
        for (int i = 0; i < wallNames.Length; i++)
        {
            Transform wall = FindChild(_rangePostTransform, wallNames[i]);
            if (wall == null)
                continue;

            BoxCollider box = wall.GetComponent<BoxCollider>();
            if (box == null)
                box = wall.gameObject.AddComponent<BoxCollider>();
            box.enabled = true;
            box.isTrigger = false;
        }

        // The lintel is overhead, not a wall. Leave it non-solid so the player
        // controller cannot catch its head on the doorway clearance.
        Transform lintel = FindChild(_rangePostTransform, "DoorLintel");
        if (lintel != null)
        {
            Collider lintelCollider = lintel.GetComponent<Collider>();
            if (lintelCollider != null)
                lintelCollider.enabled = false;
        }
    }

    private void SetupRangePostSupplies()
    {
        if (_rangePostTransform == null)
            CacheRangePostBeacon();
        if (_rangePostTransform == null)
            return;

        Transform itemsRoot = _rangePostTransform.Find("Items");
        Transform booth = FindChild(_rangePostTransform, "Model_Booth");
        if (itemsRoot == null || booth == null)
            return;

        Transform crate = FindCrate(_rangePostTransform);
        if (crate == null)
        {
            var crateObject = new GameObject("SupplyCrate");
            crate = crateObject.transform;
            crate.SetParent(itemsRoot, false);
            crate.SetPositionAndRotation(booth.TransformPoint(new Vector3(1.35f, 0.02f, -1.15f)), booth.rotation);
        }

        crate.SetParent(itemsRoot, true);
        crate.SetPositionAndRotation(booth.TransformPoint(new Vector3(1.35f, 0.02f, -1.15f)), booth.rotation);
        Collider crateCollider = crate.GetComponent<Collider>();
        if (crateCollider == null)
        {
            var box = crate.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.3f, 0f);
            box.size = new Vector3(0.82f, 0.62f, 0.82f);
            crateCollider = box;
        }
        crateCollider.enabled = true;
        crateCollider.isTrigger = false;

        EnsureOpenCrateVisual(crate);

        Transform contents = FindChild(crate, "Contents");
        if (contents == null)
        {
            var contentsObject = new GameObject("Contents");
            contents = contentsObject.transform;
            contents.SetParent(crate, false);
        }

        var supplyCrate = crate.GetComponent<SupplyCrate>();
        if (supplyCrate == null)
            supplyCrate = crate.gameObject.AddComponent<SupplyCrate>();
        if (_supplyCrate != supplyCrate)
        {
            if (_supplyCrate != null)
                _supplyCrate.Opened -= HandleCrateOpened;
            _supplyCrate = supplyCrate;
            _supplyCrate.Opened += HandleCrateOpened;
        }
        supplyCrate.ConfigureContents(contents, FindChild(crate, "LidHinge"));

        PickupItem[] pickups = itemsRoot.GetComponentsInChildren<PickupItem>(true);
        int packedIndex = 0;
        for (int i = 0; i < pickups.Length; i++)
        {
            Transform item = pickups[i].transform;
            string itemName = pickups[i].ItemName;
            if (itemName == "Map" || itemName == "Compass")
            {
                item.SetParent(itemsRoot, true);
                Transform table = FindChild(booth, "Table");
                if (table != null)
                {
                    float side = itemName == "Map" ? -0.42f : 0.42f;
                    item.SetPositionAndRotation(table.position + table.right * side + table.up * 0.12f,
                        table.rotation);
                }
                item.gameObject.SetActive(true);
                continue;
            }

            if (item.IsChildOf(contents))
                continue;

            item.SetParent(contents, true);
            int column = packedIndex % 3;
            int row = packedIndex / 3;
            item.localPosition = new Vector3((column - 1) * 0.16f, 0.14f + row * 0.08f, (row - 0.5f) * 0.12f);
            item.localRotation = Quaternion.identity;
            item.gameObject.SetActive(false);
            packedIndex++;
        }

        contents.gameObject.SetActive(false);
    }

    private static void EnsureOpenCrateVisual(Transform crate)
    {
        if (FindChild(crate, "CrateFront") != null)
            return;

        Transform legacyModel = FindChild(crate, "CrateModel");
        if (legacyModel != null)
            legacyModel.gameObject.SetActive(false);

        Transform visual = FindChild(crate, "CrateModel_Open");
        if (visual == null)
        {
            visual = new GameObject("CrateModel_Open").transform;
            visual.SetParent(crate, false);
        }

        Material wood = Resources.Load<Material>("RangePostSupplyCrate/M_WoodenCrate");
        CreateCrateVisualPart(visual, "CrateBottom", new Vector3(0f, 0.08f, 0f), new Vector3(0.82f, 0.16f, 0.82f), wood);
        CreateCrateVisualPart(visual, "CrateFront", new Vector3(0f, 0.34f, -0.36f), new Vector3(0.82f, 0.52f, 0.1f), wood);
        CreateCrateVisualPart(visual, "CrateBack", new Vector3(0f, 0.34f, 0.36f), new Vector3(0.82f, 0.52f, 0.1f), wood);
        CreateCrateVisualPart(visual, "CrateLeft", new Vector3(-0.36f, 0.34f, 0f), new Vector3(0.1f, 0.52f, 0.62f), wood);
        CreateCrateVisualPart(visual, "CrateRight", new Vector3(0.36f, 0.34f, 0f), new Vector3(0.1f, 0.52f, 0.62f), wood);

        Transform hinge = FindChild(crate, "LidHinge");
        if (hinge == null)
        {
            hinge = new GameObject("LidHinge").transform;
            hinge.SetParent(crate, false);
            hinge.localPosition = new Vector3(0f, 0.6f, 0.36f);
        }
        if (FindChild(hinge, "Lid") == null && FindChild(hinge, "LidProxy") == null)
            CreateCrateVisualPart(hinge, "Lid", new Vector3(0f, 0f, -0.36f), new Vector3(0.82f, 0.08f, 0.76f), wood);
    }

    private static void CreateCrateVisualPart(Transform parent, string partName, Vector3 localPosition,
        Vector3 localScale, Material material)
    {
        if (FindChild(parent, partName) != null)
            return;

        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = false;
            Destroy(collider);
        }
        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null && material != null)
            renderer.sharedMaterial = material;
    }

    private static Transform FindCrate(Transform root)
    {
        if (root == null)
            return null;
        if (root.name.IndexOf("crate", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindCrate(root.GetChild(i));
            if (found != null)
                return found;
        }
        return null;
    }

    private void CheckRangePostArrival()
    {
        if (_arrivedAtRangePost || _phase != Phase.Loot)
            return;
        Transform player = _playerTransform;
        if (player == null || _rangePostTransform == null)
            return;

        Vector2 playerXZ = new Vector2(player.position.x, player.position.z);
        Vector2 postXZ = new Vector2(_rangePostTransform.position.x, _rangePostTransform.position.z);
        if (Vector2.Distance(playerXZ, postXZ) > rangePostArrivalRadius)
            return;

        _arrivedAtRangePost = true;
        _gameplayHint?.Show("Press E to open the crate.");
        SetRangePostMarkerActive(false);
        if (map != null)
            map.ClearMapObjective();
        ObjectiveBeam.Clear();
        if (objectives != null)
        {
            objectives.SetAll(
                "Objective: Loot Range Post 1",
                "Status: Range Post 1 reached",
                "E - Take the Map and Compass; E - Open the crate");
        }
    }

    private static Transform FindChild(Transform root, string exactName)
    {
        if (root == null)
            return null;
        if (root.name == exactName)
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindChild(root.GetChild(i), exactName);
            if (found != null)
                return found;
        }
        return null;
    }
}
