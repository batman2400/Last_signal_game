using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameStateManager : MonoBehaviour
{
    public enum PowerBatteryLocation
    {
        Rawlins,
        Carried,
        DroppedAtCourt,
        Delivered
    }
    public const string IslandScene = "Island_Act1";
    // Compatibility aliases: all eight story acts run in the shared island scene.
    public const string Act1Scene = IslandScene;
    public const string Act2Scene = IslandScene;
    public const string Act3Scene = IslandScene;
    public const string Act4Scene = IslandScene;
    public const string Act5Scene = IslandScene;
    public const string Act6Scene = IslandScene;
    public const string Act7Scene = IslandScene;
    public const string Act8Scene = IslandScene;

    public static GameStateManager Instance { get; private set; }

    private readonly HashSet<string> _gear = new HashSet<string>();

    public int CurrentAct { get; private set; }
    public string CurrentSceneName { get; private set; }
    public bool SurvivalDrainStarted { get; private set; }
    public bool Act2PowerRestored { get; private set; }
    public PowerBatteryLocation PowerBatteryState { get; private set; } = PowerBatteryLocation.Rawlins;
    public Vector3 PowerBatteryDropPosition { get; private set; }
    public bool CaptainAlive { get; private set; } = true;
    public bool AmbushCleared { get; private set; }
    public bool DoorPowered { get; private set; }
    public bool RadioBatteryFound { get; private set; }
    public bool SignalSent { get; private set; }
    public bool WeaponStorageUnlocked { get; private set; }
    public bool CrossbowObtained { get; private set; }
    public bool LighterObtained { get; private set; }
    public bool Act1Done { get; private set; }
    public bool Act2Done { get; private set; }
    public bool Act3Done { get; private set; }
    public bool Act4Done { get; private set; }

    public void EnterAct(int act)
    {
        CurrentAct = Mathf.Clamp(act, 1, 8);
        if (Act4Done)
        {
            var map = FindAnyObjectByType<MapUI>();
            if (map != null)
                map.RevealMarker("Rawlins");
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null)
            return;

        var go = new GameObject("GameStateManager");
        go.AddComponent<GameStateManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start()
    {
        NoteScene(SceneManager.GetActiveScene().name);
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public bool HasGear(string itemName)
    {
        return !string.IsNullOrEmpty(itemName) && _gear.Contains(itemName);
    }

    public void GrantGear(string itemName)
    {
        if (!string.IsNullOrEmpty(itemName))
            _gear.Add(itemName);
    }

    public void MarkSurvivalDrainStarted()
    {
        SurvivalDrainStarted = true;
    }

    public void MarkAct2PowerRestored()
    {
        Act2PowerRestored = true;
        DoorPowered = true;
    }

    public void SetPowerBatteryState(PowerBatteryLocation location, Vector3 dropPosition = default)
    {
        PowerBatteryState = location;
        if (location == PowerBatteryLocation.DroppedAtCourt)
            PowerBatteryDropPosition = dropPosition;
    }

    public void MarkCaptainKilled() => CaptainAlive = false;
    public void MarkAmbushCleared() => AmbushCleared = true;
    public void MarkRadioBatteryFound() => RadioBatteryFound = true;
    public void MarkSignalSent() => SignalSent = true;
    public void MarkAct2WeaponObtained() => CrossbowObtained = true;
    public void MarkAct2LighterObtained() => LighterObtained = true;
    public void MarkAct1Done() => Act1Done = true;
    public void MarkAct2Done() => Act2Done = true;
    public void MarkAct3Done() => Act3Done = true;
    public void MarkAct4Done() => Act4Done = true;
    public void UnlockWeaponStorage() => WeaponStorageUnlocked = true;

    public void ApplyGearTo(SimpleInventory inventory)
    {
        if (inventory == null)
            return;

        foreach (string item in _gear)
        {
            if (inventory.GetCount(item) <= 0)
                inventory.AddItem(item, 1);
        }

        if (PowerBatteryState == PowerBatteryLocation.Carried && inventory.GetCount(BatteryCarry.ItemName) <= 0)
            inventory.AddItem(BatteryCarry.ItemName, 1);
    }

    public void ResetProgress()
    {
        _gear.Clear();
        SurvivalDrainStarted = false;
        Act2PowerRestored = false;
        PowerBatteryState = PowerBatteryLocation.Rawlins;
        PowerBatteryDropPosition = Vector3.zero;
        CaptainAlive = true;
        AmbushCleared = false;
        DoorPowered = false;
        RadioBatteryFound = false;
        SignalSent = false;
        WeaponStorageUnlocked = false;
        CrossbowObtained = false;
        LighterObtained = false;
        Act1Done = false;
        Act2Done = false;
        Act3Done = false;
        Act4Done = false;
        CurrentAct = 0;
    }

    public bool CanLoad(string sceneName)
    {
        return !string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
    }

    public bool LoadByName(string sceneName)
    {
        if (!CanLoad(sceneName))
            return false;

        UIInputState.Clear();
        CurrentSceneName = sceneName;
        SceneManager.LoadScene(sceneName);
        return true;
    }

    public bool LoadByBuildIndex(int buildIndex)
    {
        if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings)
            return false;

        string path = SceneUtility.GetScenePathByBuildIndex(buildIndex);
        if (string.IsNullOrEmpty(path))
            return false;

        return LoadByName(Path.GetFileNameWithoutExtension(path));
    }

    public void RestartCurrentAct()
    {
        UIInputState.Clear();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        NoteScene(scene.name);
    }

    private void NoteScene(string sceneName)
    {
        CurrentSceneName = sceneName;
        if (sceneName == IslandScene && CurrentAct == 0)
            CurrentAct = 1;
    }
}
