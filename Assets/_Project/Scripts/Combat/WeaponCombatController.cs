using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponCombatController : MonoBehaviour
{
    public enum WeaponType
    {
        None = 0,
        Machete = 1,
        Crossbow = 2,
        Firearm = 3,
        Grenade = 4
    }

    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private PlayerVitals vitals;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private TMP_Text weaponHudText;
    [SerializeField] private Transform viewmodelRoot;
    [SerializeField] private GameObject macheteView;
    [SerializeField] private GameObject crossbowView;
    [SerializeField] private GameObject firearmView;
    [SerializeField] private GameObject grenadeView;
    [SerializeField] private Light muzzleFlashLight;
    [SerializeField] private Material projectileMat;
    [SerializeField] private Material particleMat;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject aimReticle;
    [SerializeField] private GameplayHint gameplayHint;

    private const int CrossbowPoolSize = 10;
    private CrossbowBolt[] _boltPool;
    private readonly RaycastHit[] _aimHits = new RaycastHit[32];
    private Transform _crossbowMuzzle;
    private Vector3 _aimTarget;
    private float _defaultFieldOfView;

    private WeaponType _active = WeaponType.None;
    private float _cooldownTimer;
    private float _swingTimer;
    private float _muzzleTimer;
    private bool _knownMachete;
    private bool _knownCrossbow;
    private bool _knownFirearm;
    private bool _knownGrenade;

    public WeaponType ActiveWeapon => _active;

    private void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<SimpleInventory>();
        if (vitals == null)
            vitals = GetComponent<PlayerVitals>();
        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>(true);
    }

    private void OnEnable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged += HandleInventoryChanged;
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= HandleInventoryChanged;
    }

    private void Start()
    {
        if (playerCamera != null)
            _defaultFieldOfView = playerCamera.fieldOfView;
        if (gameplayHint == null)
            gameplayHint = FindAnyObjectByType<GameplayHint>(FindObjectsInactive.Include);
        if (muzzleFlashLight != null)
            muzzleFlashLight.enabled = false;

        CreateCrossbowPool();
        if (crossbowView != null)
        {
            Transform muzzle = crossbowView.transform.Find("Muzzle");
            if (muzzle == null)
            {
                GameObject muzzleObject = new GameObject("Muzzle");
                muzzle = muzzleObject.transform;
                muzzle.SetParent(crossbowView.transform, false);
                muzzle.localPosition = new Vector3(0.28f, -0.22f, 0.98f);
            }
            _crossbowMuzzle = muzzle;
        }
        SyncOwnedWeapons(autoEquipStrongest: true);
        RefreshViewmodels();
        RefreshHud();
    }

    private void Update()
    {
        if (_cooldownTimer > 0f)
            _cooldownTimer -= Time.deltaTime;

        if (_muzzleTimer > 0f)
        {
            _muzzleTimer -= Time.deltaTime;
            if (_muzzleTimer <= 0f && muzzleFlashLight != null)
                muzzleFlashLight.enabled = false;
        }

        AnimateViewmodel();

        if (Time.timeScale <= 0f || CombatBlocked())
        {
            SetAiming(false);
            return;
        }

        PollSwitchInput();
        UpdateCrossbowAim();
        PollAttackInput();
    }

    private bool CombatBlocked()
    {
        if (UIInputState.HasOverlay)
            return true;
        if (Act1FlowManager.BlocksGameplay || Act1FlowManager.MapIsOpen)
            return true;
        if (Act2FlowManager.BlocksGameplay || Act2FlowManager.MapIsOpen)
            return true;
        if (Act2IslandFlowManager.BlocksGameplay || Act2IslandFlowManager.MapIsOpen)
            return true;
        if (Act3FlowManager.BlocksGameplay || Act3FlowManager.MapIsOpen)
            return true;
        if (Act4FlowManager.BlocksGameplay || Act4FlowManager.MapIsOpen)
            return true;
        return false;
    }

    private void HandleInventoryChanged()
    {
        SyncOwnedWeapons(autoEquipStrongest: false);
        RefreshViewmodels();
        RefreshHud();
    }

    private void SyncOwnedWeapons(bool autoEquipStrongest)
    {
        bool hasMachete = HasWeapon(WeaponType.Machete);
        bool hasCrossbow = HasWeapon(WeaponType.Crossbow);
        bool hasFirearm = HasWeapon(WeaponType.Firearm);
        bool hasGrenade = HasWeapon(WeaponType.Grenade);

        if (autoEquipStrongest)
        {
            if (hasFirearm)
                _active = WeaponType.Firearm;
            else if (hasCrossbow)
                _active = WeaponType.Crossbow;
            else if (hasMachete)
                _active = WeaponType.Machete;
            else if (hasGrenade)
                _active = WeaponType.Grenade;
            else
                _active = WeaponType.None;
        }
        else
        {
            if (!_knownFirearm && hasFirearm)
                _active = WeaponType.Firearm;
            else if (!_knownCrossbow && hasCrossbow && _active != WeaponType.Firearm)
                _active = WeaponType.Crossbow;
            else if (!_knownMachete && hasMachete && _active == WeaponType.None)
                _active = WeaponType.Machete;
            else if (!_knownGrenade && hasGrenade && _active == WeaponType.None)
                _active = WeaponType.Grenade;
            else if (_active != WeaponType.None && !HasWeapon(_active))
                _active = PickFallbackWeapon();
        }

        _knownMachete = hasMachete;
        _knownCrossbow = hasCrossbow;
        _knownFirearm = hasFirearm;
        _knownGrenade = hasGrenade;
    }

    private bool HasWeapon(WeaponType type)
    {
        if (inventory == null)
            return false;

        switch (type)
        {
            case WeaponType.Machete: return inventory.GetCount("Machete") > 0;
            case WeaponType.Crossbow: return inventory.GetCount("Crossbow") > 0;
            case WeaponType.Firearm: return inventory.GetCount("Firearms") > 0;
            case WeaponType.Grenade: return inventory.GetCount("Grenades") > 0;
            default: return false;
        }
    }

    private WeaponType PickFallbackWeapon()
    {
        if (HasWeapon(WeaponType.Firearm)) return WeaponType.Firearm;
        if (HasWeapon(WeaponType.Crossbow)) return WeaponType.Crossbow;
        if (HasWeapon(WeaponType.Machete)) return WeaponType.Machete;
        if (HasWeapon(WeaponType.Grenade)) return WeaponType.Grenade;
        return WeaponType.None;
    }

    private void PollSwitchInput()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.digit5Key.wasPressedThisFrame && HasWeapon(WeaponType.Machete))
            Equip(WeaponType.Machete);
        else if (keyboard.digit6Key.wasPressedThisFrame && HasWeapon(WeaponType.Crossbow))
            Equip(WeaponType.Crossbow);
        else if (keyboard.digit7Key.wasPressedThisFrame && HasWeapon(WeaponType.Firearm))
            Equip(WeaponType.Firearm);
        else if (keyboard.digit8Key.wasPressedThisFrame && HasWeapon(WeaponType.Grenade))
            Equip(WeaponType.Grenade);
        else if (keyboard.qKey.wasPressedThisFrame)
            CycleWeapon();
    }

    private void Equip(WeaponType type)
    {
        SetAiming(false);
        _active = type;
        RefreshViewmodels();
        RefreshHud();
    }

    private void CycleWeapon()
    {
        var owned = new List<WeaponType>(4);
        if (HasWeapon(WeaponType.Machete)) owned.Add(WeaponType.Machete);
        if (HasWeapon(WeaponType.Crossbow)) owned.Add(WeaponType.Crossbow);
        if (HasWeapon(WeaponType.Firearm)) owned.Add(WeaponType.Firearm);
        if (HasWeapon(WeaponType.Grenade)) owned.Add(WeaponType.Grenade);
        if (owned.Count == 0)
            return;

        int index = owned.IndexOf(_active);
        Equip(owned[(index + 1) % owned.Count]);
    }

    private void PollAttackInput()
    {
        var mouse = Mouse.current;
        if (mouse == null || _cooldownTimer > 0f)
            return;

        if (_active != WeaponType.Crossbow && mouse.rightButton.wasPressedThisFrame && _active == WeaponType.Grenade)
        {
            ThrowGrenade();
            return;
        }

        if (!mouse.leftButton.wasPressedThisFrame)
            return;

        switch (_active)
        {
            case WeaponType.Machete:
                SwingMachete();
                break;
            case WeaponType.Crossbow:
                FireCrossbow();
                break;
            case WeaponType.Firearm:
                FireFirearm();
                break;
            case WeaponType.Grenade:
                ThrowGrenade();
                break;
        }
    }

    private void SwingMachete()
    {
        _cooldownTimer = 0.45f;
        _swingTimer = 0.22f;
        if (vitals != null)
            vitals.ConsumeStamina(6f);
        if (sfx != null)
            sfx.PlayMacheteSwing();

        Camera cam = Camera.main;
        if (cam == null)
            return;

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.SphereCastAll(ray, 0.45f, 3.0f, ~0, QueryTriggerInteraction.Collide);
        IDamageable bestTarget = null;
        float bestDist = float.MaxValue;
        Vector3 bestPoint = ray.origin + ray.direction * 1.5f;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null || col.transform.IsChildOf(transform))
                continue;

            var dmg = col.GetComponentInParent<IDamageable>();
            if (dmg == null || dmg.IsDead)
                continue;

            if (hits[i].distance < bestDist)
            {
                bestDist = hits[i].distance;
                bestTarget = dmg;
                bestPoint = hits[i].point;
            }
        }

        if (bestTarget != null)
        {
            CannibalAI cannibal = bestTarget as CannibalAI;
            if (cannibal == null || !cannibal.TryBackstab(transform, bestPoint))
                bestTarget.TakeDamage(42f, bestPoint, false);
        }
    }

    private void FireCrossbow()
    {
        if (inventory == null || playerCamera == null)
            return;

        int poolIndex = FindInactiveBolt();
        if (poolIndex < 0)
            return;

        if (!inventory.RemoveItem("Crossbow Bolts", 1))
        {
            gameplayHint?.Show("No bolts");
            RefreshHud();
            return;
        }

        _cooldownTimer = 1.5f;
        _swingTimer = 0.16f;
        if (sfx != null)
            sfx.PlayCrossbowFire();

        Vector3 origin = _crossbowMuzzle != null ? _crossbowMuzzle.position : playerCamera.transform.position + playerCamera.transform.forward * 0.55f;
        Vector3 direction = (_aimTarget - origin).normalized;
        if (direction.sqrMagnitude < 0.001f) direction = playerCamera.transform.forward;
        CrossbowBolt bolt = _boltPool[poolIndex];
        bolt.transform.position = origin;
        bolt.gameObject.SetActive(true);
        bolt.Launch(direction, 46f, 60f, transform.root);
        RefreshHud();
    }

    public void ToggleCrossbowFromInventory()
    {
        if (_active == WeaponType.Crossbow)
        {
            _active = WeaponType.None;
            SetAiming(false);
            RefreshViewmodels();
            RefreshHud();
            return;
        }

        if (HasWeapon(WeaponType.Crossbow))
            Equip(WeaponType.Crossbow);
    }

    private void CreateCrossbowPool()
    {
        _boltPool = new CrossbowBolt[CrossbowPoolSize];
        for (int i = 0; i < _boltPool.Length; i++)
        {
            var root = new GameObject("CrossbowBoltPool_" + i);
            var visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            visual.name = "Shaft";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            visual.transform.localScale = new Vector3(0.025f, 0.3f, 0.025f);
            var visualCollider = visual.GetComponent<Collider>();
            if (visualCollider != null) Destroy(visualCollider);
            var renderer = visual.GetComponent<Renderer>();
            if (renderer != null && projectileMat != null) renderer.sharedMaterial = projectileMat;
            var bolt = root.AddComponent<CrossbowBolt>();
            bolt.InitializePool();
            _boltPool[i] = bolt;
            root.SetActive(false);
        }
    }

    private int FindInactiveBolt()
    {
        if (_boltPool == null) return -1;
        for (int i = 0; i < _boltPool.Length; i++)
            if (_boltPool[i] != null && !_boltPool[i].gameObject.activeSelf) return i;
        return -1;
    }

    private void UpdateCrossbowAim()
    {
        bool aim = _active == WeaponType.Crossbow && Mouse.current != null && Mouse.current.rightButton.isPressed;
        if (_active == WeaponType.Crossbow && playerCamera != null)
        {
            Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            _aimTarget = ray.origin + ray.direction * 200f;
            int hitCount = Physics.RaycastNonAlloc(ray, _aimHits, 200f, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                Collider hitCollider = _aimHits[i].collider;
                if (hitCollider == null || hitCollider.transform.IsChildOf(transform.root)) continue;
                if (_aimHits[i].distance < nearest) { nearest = _aimHits[i].distance; _aimTarget = _aimHits[i].point; }
            }
        }
        SetAiming(aim);
    }

    private void SetAiming(bool aiming)
    {
        bool showCrosshair = _active == WeaponType.Crossbow && !CombatBlocked();
        if (aimReticle != null)
        {
            if (aimReticle.activeSelf != showCrosshair) aimReticle.SetActive(showCrosshair);
            aimReticle.transform.localScale = Vector3.one * (aiming ? 1.3f : 0.7f);
        }
        if (playerCamera != null && _defaultFieldOfView > 0f)
        {
            float target = aiming ? _defaultFieldOfView - 10f : _defaultFieldOfView;
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, target, Time.unscaledDeltaTime * 12f);
            if (!aiming && Mathf.Abs(playerCamera.fieldOfView - _defaultFieldOfView) < 0.1f)
                playerCamera.fieldOfView = _defaultFieldOfView;
        }
    }

    private void FireFirearm()
    {
        if (inventory == null || !inventory.RemoveItem("Ammo", 1))
        {
            RefreshHud();
            return;
        }

        _cooldownTimer = 0.16f;
        _swingTimer = 0.1f;
        if (muzzleFlashLight != null)
        {
            muzzleFlashLight.enabled = true;
            _muzzleTimer = 0.055f;
        }

        if (sfx != null)
            sfx.PlayGunshot();

        Camera cam = Camera.main;
        if (cam == null)
            return;

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.RaycastAll(ray, 80f, ~0, QueryTriggerInteraction.Ignore);
        float nearestDist = float.MaxValue;
        RaycastHit nearestHit = default;
        bool found = false;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null || col.transform.IsChildOf(transform))
                continue;
            if (hits[i].distance < nearestDist)
            {
                nearestDist = hits[i].distance;
                nearestHit = hits[i];
                found = true;
            }
        }

        if (found)
        {
            var dmg = nearestHit.collider.GetComponentInParent<IDamageable>();
            if (dmg != null && !dmg.IsDead)
                dmg.TakeDamage(30f, nearestHit.point, false);
        }

        RefreshHud();
    }

    private void ThrowGrenade()
    {
        if (inventory == null || !inventory.RemoveItem("Grenades", 1))
        {
            RefreshHud();
            return;
        }

        _cooldownTimer = 0.9f;
        _swingTimer = 0.2f;

        Camera cam = Camera.main;
        if (cam == null)
            return;

        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "ThrownGrenade";
        go.transform.position = cam.transform.position + cam.transform.forward * 0.65f + cam.transform.up * 0.05f;
        go.transform.localScale = new Vector3(0.18f, 0.18f, 0.18f);
        var renderer = go.GetComponent<Renderer>();
        if (renderer != null && projectileMat != null)
            renderer.sharedMaterial = projectileMat;

        var col = go.GetComponent<SphereCollider>();
        col.radius = 0.5f;

        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 0.5f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.linearVelocity = (cam.transform.forward + Vector3.up * 0.24f).normalized * 16f;

        var grenade = go.AddComponent<GrenadeProjectile>();
        grenade.Initialize(1.6f, 7.5f, 140f, sfx, particleMat, transform.root);

        if (_active == WeaponType.Grenade && !HasWeapon(WeaponType.Grenade))
            _active = PickFallbackWeapon();

        RefreshViewmodels();
        RefreshHud();
    }

    private void AnimateViewmodel()
    {
        if (viewmodelRoot == null)
            return;

        if (_swingTimer > 0f)
        {
            _swingTimer = Mathf.Max(0f, _swingTimer - Time.deltaTime);
            float phase = Mathf.Sin((1f - _swingTimer / 0.22f) * Mathf.PI);
            viewmodelRoot.localRotation = Quaternion.Euler(phase * 34f, -phase * 18f, 0f);
            viewmodelRoot.localPosition = new Vector3(0f, 0f, phase * 0.12f);
        }
        else
        {
            viewmodelRoot.localRotation = Quaternion.Slerp(viewmodelRoot.localRotation, Quaternion.identity, Time.deltaTime * 14f);
            viewmodelRoot.localPosition = Vector3.Lerp(viewmodelRoot.localPosition, Vector3.zero, Time.deltaTime * 14f);
        }
    }

    private void RefreshViewmodels()
    {
        if (macheteView != null) macheteView.SetActive(_active == WeaponType.Machete);
        if (crossbowView != null) crossbowView.SetActive(_active == WeaponType.Crossbow);
        if (firearmView != null) firearmView.SetActive(_active == WeaponType.Firearm);
        if (grenadeView != null) grenadeView.SetActive(_active == WeaponType.Grenade);
    }

    private void RefreshHud()
    {
        if (weaponHudText == null)
            return;

        if (_active == WeaponType.None && !HasWeapon(WeaponType.Grenade))
        {
            weaponHudText.text = "Weapon: Unarmed";
            return;
        }

        string equippedLine;
        switch (_active)
        {
            case WeaponType.Machete:
                equippedLine = "Equipped: Machete  (LMB Swing)";
                break;
            case WeaponType.Crossbow:
                int bolts = inventory != null ? inventory.GetCount("Crossbow Bolts") : 0;
                equippedLine = $"Equipped: Crossbow  ({bolts} Bolts | RMB Aim, LMB Shoot | Use to stow)";
                break;
            case WeaponType.Firearm:
                int ammo = inventory != null ? inventory.GetCount("Ammo") : 0;
                equippedLine = $"Equipped: Rifle  ({ammo} Ammo | LMB Fire)";
                break;
            case WeaponType.Grenade:
                int gCount = inventory != null ? inventory.GetCount("Grenades") : 0;
                equippedLine = $"Equipped: Grenades  ({gCount} | LMB Throw)";
                break;
            default:
                equippedLine = "Equipped: None";
                break;
        }

        var slots = new List<string>(4);
        if (HasWeapon(WeaponType.Machete)) slots.Add("[5] Machete");
        if (HasWeapon(WeaponType.Crossbow)) slots.Add("[6] Crossbow");
        if (HasWeapon(WeaponType.Firearm)) slots.Add("[7] Rifle");
        if (HasWeapon(WeaponType.Grenade))
        {
            int nades = inventory != null ? inventory.GetCount("Grenades") : 0;
            slots.Add($"[8/RMB] Grenade ({nades})");
        }

        weaponHudText.text = slots.Count > 0
            ? equippedLine + "\n" + string.Join("  ", slots)
            : equippedLine;
    }
}
