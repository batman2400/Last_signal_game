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
                "Objective: Collect 1 Stick and 1 Vine to craft an Arm Splint",
                "Status: Broken Arm (Sprint Disabled)",
                string.Empty);
        }

        UpdateCraftPrompt();
    }

    private void Update()
    {
        if (Time.timeScale == 0f || !_isInjured || !_recipeUnlocked)
            return;

        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame && HasCraftingMaterials())
            CraftArmSplint();
    }

    private bool HasCraftingMaterials()
    {
        return inventory != null
            && inventory.GetCount(stickItemName) >= 1
            && inventory.GetCount(vineItemName) >= 1;
    }

    private void UpdateCraftPrompt()
    {
        if (!publishObjectives || !_isInjured || objectiveManager == null)
            return;

        if (requireBookToCraft && !_recipeUnlocked)
        {
            objectiveManager.SetHint("Read the Instruction Book to learn the Arm Splint");
            return;
        }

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

        if (firstPersonController != null)
        {
            firstPersonController.MoveSpeed = _originalMoveSpeed;
            firstPersonController.SprintSpeed = _originalSprintSpeed;
        }

        if (publishObjectives && objectiveManager != null)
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
