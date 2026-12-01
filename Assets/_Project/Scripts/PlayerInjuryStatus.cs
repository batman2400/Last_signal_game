using System;
using StarterAssets;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class PlayerInjuryStatus : MonoBehaviour
{
    [SerializeField] private ThirdPersonController thirdPersonController;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private ObjectiveManager objectiveManager;
    [SerializeField] private float injuredMoveSpeed = 1.6f;
    [SerializeField] private float injuredSprintSpeed = 1.6f;
    [SerializeField] private string stickItemName = "Stick";
    [SerializeField] private string vineItemName = "Vine";
    [SerializeField] private UnityEvent onSplintCrafted;

    private float _originalMoveSpeed;
    private float _originalSprintSpeed;
    private bool _isInjured = true;

    public event Action OnSplintCrafted;
    public bool IsInjured => _isInjured;

    private void Awake()
    {
        if (thirdPersonController == null)
            thirdPersonController = GetComponent<ThirdPersonController>();

        if (inventory == null)
            inventory = GetComponent<SimpleInventory>();

        if (thirdPersonController != null)
        {
            _originalMoveSpeed = thirdPersonController.MoveSpeed;
            _originalSprintSpeed = thirdPersonController.SprintSpeed;
            thirdPersonController.MoveSpeed = injuredMoveSpeed;
            thirdPersonController.SprintSpeed = injuredSprintSpeed;
        }
    }

    private void OnEnable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged += UpdateCraftPrompt;
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= UpdateCraftPrompt;
    }

    private void Start()
    {
        if (objectiveManager != null)
        {
            objectiveManager.SetAll(
                "Objective: Collect 1 Stick and 1 Vine to craft an Arm Splint",
                "Status: Broken Arm (Sprint Disabled)",
                string.Empty);
        }

        UpdateCraftPrompt();
    }

    private void Update()
    {
        if (!_isInjured)
            return;

        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame && HasCraftingMaterials())
        {
            CraftArmSplint();
        }
    }

    private bool HasCraftingMaterials()
    {
        return inventory != null
            && inventory.GetCount(stickItemName) >= 1
            && inventory.GetCount(vineItemName) >= 1;
    }

    private void UpdateCraftPrompt()
    {
        if (!_isInjured || objectiveManager == null)
            return;

        objectiveManager.SetHint(HasCraftingMaterials() ? "Press C to craft Arm Splint" : string.Empty);
    }

    private void CraftArmSplint()
    {
        if (inventory == null)
            return;

        if (!inventory.RemoveItem(stickItemName, 1))
            return;

        if (!inventory.RemoveItem(vineItemName, 1))
        {
            inventory.AddItem(stickItemName, 1);
            return;
        }

        _isInjured = false;

        if (thirdPersonController != null)
        {
            thirdPersonController.MoveSpeed = _originalMoveSpeed;
            thirdPersonController.SprintSpeed = _originalSprintSpeed;
        }

        if (objectiveManager != null)
        {
            objectiveManager.SetAll(
                "Objective: Follow the trail to the Guard Post",
                "Status: Healthy (Arm Splint Applied)",
                string.Empty);
        }

        onSplintCrafted?.Invoke();
        OnSplintCrafted?.Invoke();
    }
}
