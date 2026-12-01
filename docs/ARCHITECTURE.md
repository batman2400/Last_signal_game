# LAST SIGNAL — Technical Architecture

> **Navigation:** [README](../README.md) · [Story & GDD](STORY_GDD.md) · [Implementation Plan](IMPLEMENTATION_PLAN.md) · [Art & Animation Handoff](../HANDOFF.md)

## 1. Engine, Tooling & Performance Budget

| Layer | Specification | Notes |
|---|---|---|
| **Unity Version** | `6000.6.11f1` (Unity 6 LTS) | Locked in `ProjectSettings/ProjectVersion.txt` |
| **Render Pipeline** | URP `17.6.0` | URP Lit shaders only; Global Volume (ACES Tonemapping, Bloom, Vignette) |
| **Input** | New Input System `1.20.1` | Action-mapped inputs; no legacy `Input.GetKey` hacks in new systems |
| **UI** | uGUI (`2.6.0`) + TextMeshPro | **Never use UI Toolkit**; `1920×1080` Reference Resolution `CanvasScaler` |
| **Camera** | Cinemachine `6.6.0` | Eye-level First-Person (`PlayerFollowCamera` tracking `PlayerCameraRoot`) + cutscene focus cameras |
| **Navigation / AI** | `com.unity.modules.ai` + `com.unity.ai.navigation` | Add `com.unity.ai.navigation` in Sprint 1 for `NavMeshSurface` baking |
| **Automation** | Unity CLI `1.1.0` + `com.unity.pipeline 1.0.1` | Local editor bridge on port `7800` |
| **Hardware Target** | 16 GB RAM, NVIDIA RTX 3050 (6 GB VRAM) | Sculpted Terrain, 80–90m soft shadows, particle VFX, 1K–2K textures |

---

## 2. 4-Scene Modular Structure

Rather than cramming all four acts into one monolithic scene, **LAST SIGNAL** uses **4 sequential gameplay scenes** (plus an optional `MainMenu.unity` or integrated Start Panel) connected by a persistent `GameStateManager`:

| Build Index | Scene Path | Role |
|---|---|---|
| `0` *(current PoC)* | `Assets/_Project/Scenes/IslandVerticalSlice.unity` | Working proof-of-concept vertical slice (`Assets/prototype.unity` kept as backup) |
| `0` / `1` | `Assets/_Project/Scenes/MainMenu.unity` *(or Start Panel in Act 1)* | Title, Start Game, Controls, Quit |
| `1` | `Assets/_Project/Scenes/Act1_Forest.unity` | Plane tree wake-up, Guard Post, Splint, Hunt, Traps, Army Camp |
| `2` | `Assets/_Project/Scenes/Act2_University.unity` | Wilderness route, University power restoration, interior horror, broken Comms |
| `3` | `Assets/_Project/Scenes/Act3_Ambush.unity` | Crash zone, Shovel/grave beat, Lady Captain camp, Cannibal ambush & counterattack |
| `4` | `Assets/_Project/Scenes/Act4_Endgame.unity` | Weapon Center, route to University, Mutilated Bear boss, Australian Govt rescue ending |

### Why 4 Scenes?
- **Parallel Teammate Workflow:** Gameplay programmer and artists can work in separate scenes simultaneously without `.unity` YAML merge conflicts.
- **Clean Act 1 Trap Reset:** Vietnamese pitfall traps reload `Act1_Forest.unity` cleanly with zero residual state from later acts.
- **Memory & Lighting Optimization:** Keeps terrain, NavMesh, and 1K–2K texture footprints well within the 6 GB VRAM RTX 3050 budget.

---

## 3. Logic vs. Visual Separation (`Visual` Child Pattern)

Every interactable, pickup, NPC, enemy, trap, and barrier enforces a strict parent/child hierarchy:

```text
PropOrActorParent          <-- Scripts, Colliders, NavMeshAgent, Rigidbody, AudioSource
└── Visual                 <-- Replaceable greybox mesh / final FBX prefab / Animator
```

- **Parent GameObject:** Owns gameplay identity, physics colliders, trigger volumes, `PickupItem` / `ObstacleBarrier` / `RadioBeacon` / AI scripts, and Inspector references from managers/UI.
- **`Visual` Child:** Holds only visual meshes, materials, and Animator/rig components. Artists can swap greybox primitives for final `.fbx` models freely without breaking any C# reference.

---

## 4. Inspector `UnityEvent` Hooks (Zero-Code Art/Audio Integration)

All core gameplay events expose `[SerializeField] UnityEvent` fields so artists and animators wire `Animator.SetTrigger`, `AudioSource.PlayOneShot`, and `ParticleSystem.Play` directly in the Inspector without editing C#:

| Event Hook | Owner Component | Trigger Moment |
|---|---|---|
| `onUnbuckled` | Intro Seat / Cutscene Controller | Player unbuckles from plane seat in tree (Act 1) |
| `onLanded` | Intro Fall / Injury Trigger | Player hits forest ground and fractures arm (Act 1) |
| `onPickup` | `PickupItem` | Player presses `E` to pick up an item *(existing)* |
| `onSplintCrafted` | `PlayerInjuryStatus` | Player crafts Arm Splint with `Stick` + `Vine` *(existing)* |
| `onBarrierCleared` | `ObstacleBarrier` | Player clears obstacle with required tool *(existing)* |
| `onTrapTriggered` | Pitfall Trap Trigger | Player steps into a Vietnamese pitfall trap (Act 1) |
| `onAnimalHunted` | Forest Animal AI | Animal enters `Dead` state and drops meat (Act 1) |
| `onGraveDug` | Burial Interactable / Cutscene | Player uses `Shovel` at parents' crash grave (Act 3) |
| `onAmbushStarted` | Camp Cutscene Controller | Arrow ambush triggers Cannibal spawn & chase (Act 3) |
| `onBossDefeated` | Mutilated Bear Boss AI | Bear HP reaches `0` (Act 4) |
| `onSignalTransmitted` | `RadioBeacon` | Working comms device broadcasts rescue call *(existing)* |

---

## 5. Current Baseline Scripts (`Assets/_Project/Scripts/`)

Already implemented, verified, and pushed on `main`:

| Script | Responsibility |
|---|---|
| `IInteractable.cs` | Contract for world interaction prompts and `Interact()` execution |
| `PlayerInteractor.cs` | Forgiving center-screen `Physics.SphereCast` (`radius = 0.2f`, `maxDistance = 3.2f`) from `Camera.main` for `IInteractable` prompts, `E` key interact, and hiding `PromptText` + `Crosshair` on `WinPanel` |
| `PickupItem.cs` | Collectible item wrapper with `Visual` child and `onPickup` `UnityEvent` |
| `SimpleInventory.cs` | Item storage, quantity queries, and item consumption |
| `ObjectiveManager.cs` | Sequential objective tracking and HUD prompt updates |
| `PlayerInjuryStatus.cs` | Broken-arm movement/sprint penalty on `StarterAssets.FirstPersonController`, Arm Splint crafting (`Stick` + `Vine`), `onSplintCrafted` |
| `ObstacleBarrier.cs` | Tool-gated barrier clearance (`onBarrierCleared`) |
| `RadioBeacon.cs` | Comms console interaction, indicator material swap, `onSignalTransmitted` |
| `MissionFlowManager.cs` | Vertical slice progression coordinator |

---

## 6. Target Core Systems & Game AI Architecture

### Folder Blueprint

```text
Assets/_Project/
├── Art/
│   ├── Models/
│   ├── Materials/
│   ├── Textures/
│   ├── Animations/
│   ├── Audio/
│   └── VFX/
├── Materials/              # Existing greybox URP Lit materials
├── Prefabs/                # Reusable FPP_Player.prefab, props, traps, enemies, pickups, UI panels
├── Scenes/                 # IslandVerticalSlice + Act1..Act4 (+ MainMenu)
└── Scripts/
    ├── Core/               # GameStateManager, CutsceneSequenceController, SimpleSfxPlayer
    ├── Player/             # PlayerVitals, PlayerInjuryStatus, PlayerInteractor, SimpleInventory
    ├── Combat/             # WeaponCombatController, Projectile, GrenadeProjectile, IDamageable
    ├── AI/                 # EnemyStateMachine, AIState, ForestAnimalAI, CannibalAI, MutilatedBearBossAI
    ├── World/              # PickupItem, ObstacleBarrier, PitfallTrap, GeneratorPower, RadioBeacon
    └── UI/                 # GameUIController, MapController, CompassHUD, BossHealthBarUI
```

### Reusable FPP Player Rig (`Assets/_Project/Prefabs/FPP_Player.prefab`)

All scenes (`IslandVerticalSlice` and `Act1`–`Act4`) share the unified `FPP_Player.prefab` containing:
- **`PlayerCapsule`:** Starter Assets `FirstPersonController`, `CharacterController`, `StarterAssetsInputs`, `PlayerInput`, `SimpleInventory`, `PlayerInteractor`, `PlayerInjuryStatus`, and eye-level `PlayerCameraRoot` (`y = 1.375`).
- **`PlayerFollowCamera`:** Eye-level `CinemachineCamera` (`CameraDistance = 0`) tracking `PlayerCameraRoot`.
- **`MainCamera`:** Tagged `MainCamera` with `CinemachineBrain`, `AudioListener`, and URP `UniversalAdditionalCameraData`.

### Core Gameplay Modules

1. **`GameStateManager` (`DontDestroyOnLoad`):**
   - Lightweight singleton persisting unlocked inventory/equipment (`Map`, `Compass`, `Crossbow`, `Machete`, `Firearms`, `TacticalSuit`, `Grenades`, `WorkingCommsDevice`) and current Act across scene loads.
   - Provides `LoadAct(string sceneName)`, `RestartCurrentAct()`, and clean reset on New Game.
2. **`PlayerVitals`:**
   - Tracks `Health` (0–100), `Stamina` (0–100), and `Armor` (0 normally; upgraded via `Tactical Suit` in Act 4 to mitigate incoming damage).
   - Gradual Health/Stamina drain activates after reading the `Map` in Act 1; restored via consumable hotkeys (`Painkillers`, `Water Bottle`, `Chocolates`, `Canned Rations`, cooked meat).
3. **`WeaponCombatController`:**
   - Unified weapon switching and `IDamageable` hit delivery:
     - **Machete:** Fast melee arc check + stamina cost.
     - **Crossbow:** Silent projectile with recoverable/ammo tracking (Act 3).
     - **Firearms:** Hitscan/fast projectile with muzzle VFX + spread (Act 4 Weapon Center).
     - **Grenades:** Physics rigidbody throw with fuse timer, explosion VFX, radial AoE damage, and **boss stagger impulse** against the Mutilated Bear.
4. **`CutsceneSequenceController`:**
   - Event/timeline-driven beat player managing player input lock, Cinemachine virtual camera focus, subtitle text, fade transitions, and `UnityEvent` callbacks for:
     - Act 1 tree unbuckle & fall
     - Act 3 parents' grave digging
     - Act 3 nightfall camp & tastefully framed ambush sequence
     - Act 4 rescue signal transmission
5. **`GameUIController`:**
   - `1920×1080` uGUI + TextMeshPro HUD: centered `6×6` white dot `Canvas/Crosshair` (hidden alongside `PromptText` when `WinPanel` is active), Health/Stamina/Armor bars, active weapon & consumable slots, interactive **Map** (`M`) overlay, **Compass** bearing strip, Damage/Injury **Vignette**, **Boss HP Bar**, Start / Pause (`Esc`) / Game Over / Finale Win panels.
6. **`SimpleSfxPlayer`:**
   - Plays assigned `AudioClip`s when present and generates clean procedural fallback tones (`AudioClip.Create`) when clips are unassigned so gameplay audio feedback works even during greybox testing.

### Game AI Architecture (`NavMeshAgent` + Finite State Machine)

All AI actors share a clean `EnemyStateMachine` driven by modular `AIState` classes (`Enter()`, `Tick()`, `Exit()`) over Unity's `NavMeshAgent`:

```mermaid
flowchart LR
    subgraph Animal["Forest Animal AI (Act 1)"]
        AW["Wander"] -->|"Player within alert radius"| AF["Flee"]
        AF -->|"Safe distance"| AW
        AW -->|"HP <= 0"| AD["Dead (Drops Meat)"]
        AF -->|"HP <= 0"| AD
    end

    subgraph Cannibal["Cannibal Pack AI (Acts 3-4)"]
        CI["Idle / Feed"] -->|"Sight / Sound"| CA["Alert"]
        CA -->|"Target confirmed"| CC["Chase"]
        CC -->|"Distance > maxLeashDistance"| CR["Leash Reset -> Idle / Feed"]
        CC -->|"In melee/arrow range"| CK["Attack"]
        CK -->|"Out of range"| CC
        CC -->|"HP <= 0"| CD["Dead"]
        CK -->|"HP <= 0"| CD
    end
```

```mermaid
stateDiagram-v2
    [*] --> Patrol
    Patrol --> RoarAggro: Player enters arena
    RoarAggro --> ChargeOrSwipe: Roar complete
    ChargeOrSwipe --> Stagger: Grenade AoE hit
    Stagger --> ChargeOrSwipe: Recover
    ChargeOrSwipe --> Dead: HP <= 0
    Stagger --> Dead: HP <= 0
```

- **Cannibal Chase Leash (`maxLeashDistance`):** Guarantees Act 3's flee beat works reliably—once the player sprints beyond the leash radius from the camp origin, pursuing cannibals drop aggro and return to feed near the camp until the player returns armed with `Crossbow` + `Machete`.
- **Mutilated Bear Boss:** Integrates with `BossHealthBarUI` on `Roar/Aggro` and switches to vulnerable `Stagger` when hit by Act 4 Grenades, rewarding tactical weapon + grenade use.
