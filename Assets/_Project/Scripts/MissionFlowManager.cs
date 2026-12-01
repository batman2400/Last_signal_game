using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MissionFlowManager : MonoBehaviour
{
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private ObjectiveManager objectiveManager;
    [SerializeField] private PlayerInjuryStatus injuryStatus;
    [SerializeField] private ObstacleBarrier overgrownVines;
    [SerializeField] private RadioBeacon radioBeacon;
    [SerializeField] private GameObject winPanel;

    private bool _splintCrafted;
    private bool _macheteCollected;
    private bool _vinesCleared;
    private bool _batteryCollected;
    private bool _won;

    private void Start()
    {
        if (winPanel != null)
            winPanel.SetActive(false);

        if (injuryStatus != null)
        {
            _splintCrafted = !injuryStatus.IsInjured;
            injuryStatus.OnSplintCrafted += HandleSplintCrafted;
        }

        if (inventory != null)
        {
            inventory.OnInventoryChanged += HandleInventoryChanged;
            if (inventory.GetCount("Machete") >= 1)
                _macheteCollected = true;
            if (inventory.GetCount("Radio Battery") >= 1)
                _batteryCollected = true;
        }

        if (overgrownVines != null)
        {
            _vinesCleared = overgrownVines.IsCleared;
            overgrownVines.OnBarrierCleared += HandleBarrierCleared;
        }

        if (radioBeacon != null)
        {
            _won = radioBeacon.IsActivated;
            radioBeacon.OnSignalTransmitted += HandleSignalTransmitted;
        }

        UpdateObjective();
    }

    private void OnDestroy()
    {
        if (injuryStatus != null)
            injuryStatus.OnSplintCrafted -= HandleSplintCrafted;

        if (inventory != null)
            inventory.OnInventoryChanged -= HandleInventoryChanged;

        if (overgrownVines != null)
            overgrownVines.OnBarrierCleared -= HandleBarrierCleared;

        if (radioBeacon != null)
            radioBeacon.OnSignalTransmitted -= HandleSignalTransmitted;
    }

    private void Update()
    {
        if (_won && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    private void HandleSplintCrafted()
    {
        _splintCrafted = true;
        UpdateObjective();
    }

    private void HandleInventoryChanged()
    {
        if (inventory == null)
            return;

        if (inventory.GetCount("Machete") >= 1)
            _macheteCollected = true;

        if (inventory.GetCount("Radio Battery") >= 1)
            _batteryCollected = true;

        UpdateObjective();
    }

    private void HandleBarrierCleared()
    {
        _vinesCleared = true;
        UpdateObjective();
    }

    private void HandleSignalTransmitted()
    {
        _won = true;
        UpdateObjective();
    }

    private void UpdateObjective()
    {
        if (objectiveManager == null)
            return;

        if (_won)
        {
            objectiveManager.SetObjective("Objective: Rescue Signal Transmitted!");
            if (winPanel != null)
                winPanel.SetActive(true);
            return;
        }

        if (_batteryCollected)
        {
            objectiveManager.SetObjective("Objective: Reach the University Comms Room and activate the Radio");
            return;
        }

        if (_vinesCleared)
        {
            objectiveManager.SetObjective("Objective: Search the camp ahead for a Radio Battery");
            return;
        }

        if (_macheteCollected)
        {
            objectiveManager.SetObjective("Objective: Use the Machete to clear the overgrown jungle path");
            return;
        }

        if (_splintCrafted)
        {
            objectiveManager.SetObjective("Objective: Follow the trail to the Guard Post and find a Machete");
            return;
        }

        objectiveManager.SetObjective("Objective: Collect 1 Stick and 1 Vine to craft an Arm Splint");
    }
}
