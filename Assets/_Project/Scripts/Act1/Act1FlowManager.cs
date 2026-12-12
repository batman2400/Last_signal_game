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
    [SerializeField, Min(1f)] private float rangePostArrivalRadius = 5f;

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
    private GameObject _rangePostBeacon;
    private GameObject _rationsBeacon;
    private Transform _rangePostTransform;
    private Transform _rationsMapTarget;
    private Transform _wildlifeMapTarget;
    private Transform _campMapTarget;
    private bool _rationsCollected;
    private bool _arrivedAtRangePost;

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
        // Splint phase removed from Act 1 flow.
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
        // Splint phase removed from Act 1 flow.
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
        CacheRangePostBeacon();
        CacheMapObjectiveTargets();
        SetRangePostMarkerActive(false);
        ConfigureRangePostWallColliders();
        SetupRangePostSupplies();
        SetupNextLocationBeacon();
        SetLookEnabled(true);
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
            "Objective: Follow the trail to the post",
            "Status: Arm hurt - keep moving",
            "Range Post 1 is ahead - get map, compass, bandages, food");
    }

    private void HandleBook()
    {
        // Book is optional in the new flow; keep as no-op hint refresh only before map.
        if (_phase != Phase.Loot || objectives == null)
            return;
        objectives.SetHint("Read the Map (M) to start survival drain");
    }

    // HandleSplint removed with splint phase.

    private void HandleMap()
    {
        _phase = Phase.Survive;
        SetNextMapObjective(_rationsMapTarget, "Rations");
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
        if (map != null)
        {
            map.RevealMarker("Wildlife");
            map.RevealMarker("Traps");
        }
        SetNextMapObjective(_campMapTarget, "Army Camp 1");
        if (dayNight != null)
            dayNight.NotifyAnimalHunted();
        if (campfire != null)
            campfire.NotifyHunted();
        if (objectives == null)
            return;

        objectives.SetAll(
            "Objective: Reach Army Camp 1 and light a campfire with 3 Sticks",
            "Status: Night is falling",
            "Stay out of the trap pits");
    }

    private void HandleNight()
    {
        if (_phase == Phase.Done || objectives == null || _phase == Phase.Camp)
            return;

        objectives.SetHint("Night has fallen. Hunt, then reach Army Camp 1.");
    }

    private void HandleCampfire()
    {
        _phase = Phase.Done;
        _complete = true;
        if (map != null)
            map.ClearMapObjective();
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
        if (_phase != Phase.Survive || _rationsCollected || inventory == null
            || inventory.GetCount("Canned Rations") <= 0)
            return;

        _rationsCollected = true;
        if (map != null)
        {
            map.RevealMarker("Wildlife");
            SetNextMapObjective(_wildlifeMapTarget, "Wildlife");
        }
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
        _rationsMapTarget = FindLocation("Rations1", "PF_Rations1");
        _wildlifeMapTarget = animal != null ? animal.transform : FindLocation("Wildlife", "PF_Wildlife");
        _campMapTarget = FindLocation("ArmyCamp1", "PF_ArmyCamp1");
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
    }

    private void SetRangePostMarkerActive(bool active)
    {
        CacheRangePostBeacon();
        if (_rangePostBeacon != null)
            _rangePostBeacon.SetActive(active);

        var post = GameObject.Find("RangePost1");
        if (post == null)
            post = GameObject.Find("PF_RangePost1");
        if (post == null)
            return;
        var light = post.transform.Find("Model_Booth/RangePostMarkerLight");
        if (light != null)
            light.gameObject.SetActive(active);
    }

    private void ConfigureRangePostWallColliders()
    {
        if (_rangePostTransform == null)
            CacheRangePostBeacon();
        if (_rangePostTransform == null)
            return;

        string[] wallNames = { "WallBack", "WallLeft", "WallRight", "WallFrontLeft", "WallFrontRight", "DoorLintel" };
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
            crate.SetPositionAndRotation(booth.TransformPoint(new Vector3(-1.4f, 0.81f, 0.8f)), booth.rotation);

            GameObject crateModel = Resources.Load<GameObject>("RangePostSupplyCrate/Crate");
            if (crateModel != null)
            {
                GameObject model = Instantiate(crateModel, crate);
                model.name = "CrateModel";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
                Material crateMaterial = Resources.Load<Material>("RangePostSupplyCrate/M_WoodenCrate");
                if (crateMaterial != null)
                {
                    for (int i = 0; i < renderers.Length; i++)
                        renderers[i].sharedMaterial = crateMaterial;
                }
                if (renderers.Length > 0)
                {
                    Bounds bounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                        bounds.Encapsulate(renderers[i].bounds);
                    float longestSide = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                    if (longestSide > 0.001f)
                        model.transform.localScale *= 0.78f / longestSide;

                    bounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                        bounds.Encapsulate(renderers[i].bounds);
                    model.transform.position += new Vector3(
                        crate.position.x - bounds.center.x,
                        crate.position.y - bounds.min.y,
                        crate.position.z - bounds.center.z);
                }
            }
        }

        crate.SetParent(itemsRoot, true);
        if (crate.GetComponent<Collider>() == null)
        {
            var collider = crate.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.3f, 0f);
            collider.size = new Vector3(0.82f, 0.62f, 0.82f);
        }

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
        supplyCrate.ConfigureContents(contents);

        PickupItem[] pickups = itemsRoot.GetComponentsInChildren<PickupItem>(true);
        int packedIndex = 0;
        for (int i = 0; i < pickups.Length; i++)
        {
            Transform item = pickups[i].transform;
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

    private void SetupNextLocationBeacon()
    {
        GameObject nextLocation = GameObject.Find("Rations1");
        if (nextLocation == null)
            nextLocation = GameObject.Find("PF_Rations1");
        if (nextLocation == null)
            return;

        Transform marker = FindChild(nextLocation.transform, "GuideBeacon_Rations1");
        if (marker == null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "GuideBeacon_Rations1";
            Collider markerCollider = go.GetComponent<Collider>();
            if (markerCollider != null)
                Destroy(markerCollider);
            go.transform.SetParent(nextLocation.transform, false);
            go.transform.localPosition = new Vector3(0f, 12f, 0f);
            go.transform.localScale = new Vector3(0.28f, 12f, 0.28f);

            Renderer renderer = go.GetComponent<Renderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (renderer != null && shader != null)
            {
                var material = new Material(shader);
                Color beaconColor = new Color(0.25f, 0.85f, 1f, 0.35f);
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", beaconColor);
                if (material.HasProperty("_Color")) material.SetColor("_Color", beaconColor);
                if (material.HasProperty("_EmissionColor"))
                {
                    material.SetColor("_EmissionColor", new Color(0.3f, 1.4f, 2f));
                    material.EnableKeyword("_EMISSION");
                }
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        _rationsBeacon = marker != null ? marker.gameObject : FindChild(nextLocation.transform, "GuideBeacon_Rations1")?.gameObject;
        if (_rationsBeacon != null)
            _rationsBeacon.SetActive(false);
    }

    private void CheckRangePostArrival()
    {
        if (_arrivedAtRangePost || _phase != Phase.Loot)
            return;
        if (_rangePostTransform == null)
            CacheRangePostBeacon();

        Transform player = inventory != null ? inventory.transform : FindAnyObjectByType<CharacterController>()?.transform;
        if (player == null || _rangePostTransform == null)
            return;

        Vector2 playerXZ = new Vector2(player.position.x, player.position.z);
        Vector2 postXZ = new Vector2(_rangePostTransform.position.x, _rangePostTransform.position.z);
        if (Vector2.Distance(playerXZ, postXZ) > rangePostArrivalRadius)
            return;

        _arrivedAtRangePost = true;
        SetRangePostMarkerActive(false);
        SetNextMapObjective(_rationsMapTarget, "Rations");
        if (_rationsBeacon != null)
            _rationsBeacon.SetActive(true);
        if (objectives != null)
        {
            objectives.SetAll(
                "Objective: Collect your supplies",
                "Status: Rangepost 1 reached",
                "The map and compass are on the table. Bump into supplies to collect them. Next: Rations 1");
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
