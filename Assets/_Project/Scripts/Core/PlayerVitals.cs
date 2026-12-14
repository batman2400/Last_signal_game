using StarterAssets;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerVitals : MonoBehaviour
{
    public const float MaxHealth = 100f;
    public const float MaxStamina = 100f;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private FirstPersonController firstPersonController;
    [SerializeField] private StarterAssetsInputs inputs;
    [SerializeField] private PlayerInjuryStatus injury;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private Image healthFill;
    [SerializeField] private Image staminaFill;
    [SerializeField] private Image armorFill;
    [SerializeField] private DamageVignette damageVignette;
    [SerializeField] private float armorMitigation = 0.55f;
    [SerializeField] private float healthDrainPerSecond = 0.22f;
    [SerializeField] private float staminaDrainPerSecond = 0.4f;
    [SerializeField] private float sprintDrainPerSecond = 7f;

    public UnityEvent onDied;

    public float Health { get; private set; } = 100f;
    public float HealthFillAmount => healthFill != null ? healthFill.fillAmount : Mathf.Clamp01(Health / MaxHealth);
    public float Stamina { get; private set; } = 100f;
    public float StaminaFillAmount => staminaFill != null ? staminaFill.fillAmount : Mathf.Clamp01(Stamina / MaxStamina);
    public float Armor { get; private set; }
    public bool DrainActive { get; private set; }

    private float _baseSprint = 6f;
    private bool _dead;

    private void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<SimpleInventory>();
        if (firstPersonController == null)
            firstPersonController = GetComponent<FirstPersonController>();
        if (inputs == null)
            inputs = GetComponent<StarterAssetsInputs>();
        if (injury == null)
            injury = GetComponent<PlayerInjuryStatus>();

        if (firstPersonController != null)
            _baseSprint = firstPersonController.SprintSpeed;
    }

    private void Start()
    {
        RefreshBars();
    }

    public void BeginSurvivalDrain()
    {
        DrainActive = true;
    }

    public void Heal(float amount)
    {
        SetHealth(Health + amount);
    }

    public void SetHealth(float value)
    {
        Health = Mathf.Clamp(value, 0f, MaxHealth);
        RefreshBars();
        if (Health <= 0f && !_dead)
        {
            _dead = true;
            onDied?.Invoke();
        }
    }

    public void ResetForRespawn()
    {
        _dead = false;
        Armor = 0f;
        Health = MaxHealth;
        Stamina = MaxStamina;
        DrainActive = GameStateManager.Instance != null && GameStateManager.Instance.SurvivalDrainStarted;
        RefreshBars();
    }

    public void RestoreStamina(float amount)
    {
        Stamina = Mathf.Clamp(Stamina + amount, 0f, MaxStamina);
        RefreshBars();
    }

    public void ConsumeStamina(float amount)
    {
        if (amount <= 0f)
            return;
        Stamina = Mathf.Clamp(Stamina - amount, 0f, MaxStamina);
        RefreshBars();
    }

    public void EquipTacticalSuit(float armorAmount = 100f)
    {
        Armor = Mathf.Clamp(Mathf.Max(Armor, armorAmount), 0f, 100f);
        RefreshBars();
    }

    public void TakeDamage(float rawDamage)
    {
        if (_dead || rawDamage <= 0f)
            return;

        float healthDamage = rawDamage;
        if (Armor > 0f)
        {
            float absorbed = Mathf.Min(Armor, rawDamage * armorMitigation);
            Armor -= absorbed;
            healthDamage = Mathf.Max(1f, rawDamage - absorbed);
        }

        SetHealth(Health - healthDamage);
        if (damageVignette != null)
            damageVignette.Pulse();
        if (sfx != null)
            sfx.PlayPain();

    }

    public void ApplyDamage(float healthLoss, float staminaLoss)
    {
        SetHealth(Health - Mathf.Max(0f, healthLoss));
        Stamina = Mathf.Clamp(Stamina - Mathf.Max(0f, staminaLoss), 0f, MaxStamina);
        RefreshBars();
    }

    public void SetHealthAndStaminaPercent(float healthPercent, float staminaPercent)
    {
        SetHealth(Mathf.Clamp01(healthPercent) * MaxHealth);
        Stamina = Mathf.Clamp01(staminaPercent) * MaxStamina;
        RefreshBars();
    }

    public bool TryUseItem(string itemName)
    {
        if (inventory == null || string.IsNullOrEmpty(itemName))
            return false;

        switch (itemName)
        {
            case "Bandages":
                return TryConsume("Bandages", 25f, 0f);
            case "Bandage":
                return TryConsume("Bandage", 25f, 0f);
            case "Medkit":
                return TryConsume("Medkit", 60f, 0f);
            case "Painkillers":
                return TryConsume("Painkillers", 35f, 0f);
            case "Water Bottle":
                return TryConsume("Water Bottle", 0f, 30f);
            case "Chocolates":
                return TryConsume("Chocolates", 15f, 25f);
            case "Canned Rations":
                return TryConsume("Canned Rations", 30f, 45f);
            case "Cooked Meat":
                return TryConsume("Cooked Meat", 30f, 30f);
            default:
                return false;
        }
    }

    private void Update()
    {
        if (_dead)
            return;

        if (DrainActive && Time.timeScale > 0f)
        {
            SetHealth(Health - healthDrainPerSecond * Time.deltaTime);
            Stamina -= staminaDrainPerSecond * Time.deltaTime;

            bool moving = inputs != null && inputs.move.sqrMagnitude > 0.01f;
            if (inputs != null && inputs.sprint && moving)
                Stamina -= sprintDrainPerSecond * Time.deltaTime;
        }

        Stamina = Mathf.Clamp(Stamina, 0f, MaxStamina);
        ApplySprintGate();
        RefreshBars();

        if (Time.timeScale > 0f
            && !Act1FlowManager.BlocksGameplay
            && !Act2FlowManager.BlocksGameplay
            && !Act3FlowManager.BlocksGameplay
            && !Act4FlowManager.BlocksGameplay)
            PollConsumables();

        if (Health <= 0f)
        {
            SetHealth(0f);
        }
    }

    private void ApplySprintGate()
    {
        if (firstPersonController == null)
            return;
        if (injury != null && injury.IsInjured)
            return;

        float targetSprint = Mathf.Max(_baseSprint, firstPersonController.MoveSpeed * 1.5f);
        firstPersonController.SprintSpeed = Stamina > 1f ? targetSprint : firstPersonController.MoveSpeed;
    }

    private void PollConsumables()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || inventory == null)
            return;

        if (keyboard.digit1Key.wasPressedThisFrame)
            TryConsume("Painkillers", 35f, 0f);
        else if (keyboard.digit2Key.wasPressedThisFrame)
            TryConsume("Water Bottle", 0f, 30f);
        else if (keyboard.digit3Key.wasPressedThisFrame)
            TryConsume("Chocolates", 15f, 25f);
        else if (keyboard.digit4Key.wasPressedThisFrame)
            TryConsume("Canned Rations", 30f, 45f);
    }

    private bool TryConsume(string itemName, float health, float stamina)
    {
        if (!inventory.RemoveItem(itemName, 1))
            return false;

        if (health > 0f)
            Heal(health);
        if (stamina > 0f)
            RestoreStamina(stamina);
        if (sfx != null)
            sfx.PlayConsume();
        return true;
    }

    private void RefreshBars()
    {
        if (healthFill != null)
            healthFill.fillAmount = MaxHealth > 0f ? Mathf.Clamp01(Health / MaxHealth) : 0f;
        if (staminaFill != null)
            staminaFill.fillAmount = MaxStamina > 0f ? Mathf.Clamp01(Stamina / MaxStamina) : 0f;
        if (armorFill != null)
            armorFill.fillAmount = Armor / 100f;
    }

}
