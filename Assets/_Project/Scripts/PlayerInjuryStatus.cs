using System;
using StarterAssets;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class PlayerInjuryStatus : MonoBehaviour
{
    [SerializeField] private FirstPersonController firstPersonController;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private ObjectiveManager objectiveManager;
    [SerializeField] private float injuredMoveSpeed = 1.6f;
    [SerializeField] private float injuredSprintSpeed = 1.6f;
    [SerializeField] private string stickItemName = "Stick";
    [SerializeField] private string vineItemName = "Vine";
    [SerializeField] private bool requireBookToCraft = false;
    [SerializeField] private bool startInjured = true;
    [SerializeField] private bool publishObjectives = true;
    [SerializeField] private UnityEvent onSplintCrafted;

    private float _originalMoveSpeed;
    private float _originalSprintSpeed;
    private bool _isInjured = true;
    private bool _recipeUnlocked = true;

    public event Action OnSplintCrafted;
    public bool IsInjured => _isInjured;
    public bool IsRecipeUnlocked => _recipeUnlocked;

    public void UnlockSplintRecipe()
    {
        _recipeUnlocked = true;
        UpdateCraftPrompt();
    }

    public void ApplyBrokenArm()
    {
        _isInjured = true;
        if (firstPersonController != null)
        {
            firstPersonController.MoveSpeed = injuredMoveSpeed;
            firstPersonController.SprintSpeed = injuredSprintSpeed;
        }

        UpdateCraftPrompt();
    }

    public void ForceHeal()
    {
        if (!_isInjured)
            return;

        _isInjured = false;
        if (firstPersonController != null)
        {
            firstPersonController.MoveSpeed = _originalMoveSpeed;
            firstPersonController.SprintSpeed = _originalSprintSpeed;
        }
    }

    public bool HasCraftingMaterials()
    {
        return inventory != null
            && inventory.GetCount(stickItemName) >= 1
            && inventory.GetCount(vineItemName) >= 1;
    }

    public bool TryCraftArmSplint()
    {
        if (!_isInjured)
            return false;
        if (!HasCraftingMaterials())
            return false;
        CraftArmSplint();
        return !_isInjured;
    }

    private void Awake()
    {
        if (firstPersonController == null)
            firstPersonController = GetComponent<FirstPersonController>();

        if (inventory == null)
            inventory = GetComponent<SimpleInventory>();

        _recipeUnlocked = !requireBookToCraft;
        _isInjured = startInjured;

        if (firstPersonController != null)
        {
            _originalMoveSpeed = firstPersonController.MoveSpeed;
            _originalSprintSpeed = firstPersonController.SprintSpeed;
            if (startInjured)
            {
                firstPersonController.MoveSpeed = injuredMoveSpeed;
                firstPersonController.SprintSpeed = injuredSprintSpeed;
            }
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
        if (publishObjectives && objectiveManager != null)
        {
            objectiveManager.SetAll(
                "Objective: Pick up the Stick and Vine in front of you",
                "Status: Broken Arm (Sprint Disabled)",
                string.Empty);
        }

        UpdateCraftPrompt();
    }

    private void Update()
    {
        // Auto-craft is triggered by Act1FlowManager on inventory change (new story order).
        // Manual C-key craft intentionally disabled to avoid conflicting prompts/flow.
    }

    private void UpdateCraftPrompt()
    {
        if (!publishObjectives || !_isInjured || objectiveManager == null)
            return;

        if (requireBookToCraft && !_recipeUnlocked)
        {
            objectiveManager.SetHint(string.Empty);
            return;
        }

        objectiveManager.SetHint(string.Empty);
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

        if (firstPersonController != null)
        {
            firstPersonController.MoveSpeed = _originalMoveSpeed;
            firstPersonController.SprintSpeed = _originalSprintSpeed;
        }

        if (publishObjectives && objectiveManager != null)
        {
            objectiveManager.SetAll(
                "Objective: Follow the trail to Range Post 1",
                "Status: Healthy (Arm Splint Applied)",
                string.Empty);
        }

        onSplintCrafted?.Invoke();
        OnSplintCrafted?.Invoke();
    }
}
