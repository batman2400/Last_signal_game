using StarterAssets;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerVitals : MonoBehaviour
{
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
    public float Stamina { get; private set; } = 100f;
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
        Health = Mathf.Clamp(Health + amount, 0f, 100f);
        RefreshBars();
    }

    public void RestoreStamina(float amount)
    {
        Stamina = Mathf.Clamp(Stamina + amount, 0f, 100f);
        RefreshBars();
    }

    public void ConsumeStamina(float amount)
    {
        if (amount <= 0f)
            return;
        Stamina = Mathf.Clamp(Stamina - amount, 0f, 100f);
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

        Health = Mathf.Clamp(Health - healthDamage, 0f, 100f);
        if (damageVignette != null)
            damageVignette.Pulse();
        if (sfx != null)
            sfx.PlayPain();

        RefreshBars();
        if (Health <= 0f)
        {
            _dead = true;
            onDied?.Invoke();
        }
    }

    public void ApplyDamage(float healthLoss, float staminaLoss)
    {
        Health = Mathf.Clamp(Health - Mathf.Max(0f, healthLoss), 0f, 100f);
        Stamina = Mathf.Clamp(Stamina - Mathf.Max(0f, staminaLoss), 0f, 100f);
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
            case "Painkillers":
                return TryConsume("Painkillers", 35f, 0f);
            case "Water Bottle":
                return TryConsume("Water Bottle", 0f, 30f);
            case "Chocolates":
                return TryConsume("Chocolates", 15f, 25f);
            case "Canned Rations":
                return TryConsume("Canned Rations", 30f, 45f);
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
            Health -= healthDrainPerSecond * Time.deltaTime;
            Stamina -= staminaDrainPerSecond * Time.deltaTime;

            bool moving = inputs != null && inputs.move.sqrMagnitude > 0.01f;
            if (inputs != null && inputs.sprint && moving)
                Stamina -= sprintDrainPerSecond * Time.deltaTime;
        }

        Health = Mathf.Clamp(Health, 0f, 100f);
        Stamina = Mathf.Clamp(Stamina, 0f, 100f);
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
            _dead = true;
            Health = 0f;
            RefreshBars();
            onDied?.Invoke();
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
            healthFill.fillAmount = Health / 100f;
        if (staminaFill != null)
            staminaFill.fillAmount = Stamina / 100f;
        if (armorFill != null)
            armorFill.fillAmount = Armor / 100f;
    }

#if UNITY_EDITOR
    private float _nextBlockerLogTime;

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.collider == null || hit.normal.y >= 0.65f)
            return;
        if (Time.unscaledTime < _nextBlockerLogTime)
            return;

        _nextBlockerLogTime = Time.unscaledTime + 1f;
        Bounds b = hit.collider.bounds;
        Debug.Log($"[BlockerHit] {hit.collider.gameObject.name} ({hit.collider.GetType().Name}) point={hit.point} normal={hit.normal} boundsCenter={b.center} boundsSize={b.size}");
    }
#endif
}
