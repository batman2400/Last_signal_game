# HUD and Act 2 polish report

# Boar combat and respawn report

## Implementation record

- **Boar behavior:** Removed pre-hit noise/near-player alerting. The first bolt enters Charge, calm wander uses 40% speed, and BoltHits still kills at three. The red objective is permanently dismissed at 40 m or when a cached boar collider is visible within 60 m.
- **Crosshair and firing:** Crossbow-equipped state keeps a small center reticle visible and RMB enlarges it. A cached 200 m center-camera ray ignores the player's hierarchy; bolts spawn at the cached viewmodel muzzle and fly toward the hit point or 200 m target. Pool size and 1.5 s reload remain unchanged.
- **Boar attack:** Cached PlayerVitals receives `SetHealth(current * 0.5)` on the first successful contact and `SetHealth(0)` on the second; attacks are gated at 1.5 s.
- **Boar ground contact:** The root now sits at the sampled ground position. Primitive visuals are raised by a visual pivot so feet meet ground; capsule and NavMeshAgent cover 1.3 m from ground contact. Root is clamped to terrain at the existing 10 Hz AI cadence.
- **Raw Meat:** Death raycasts to ground at the boar's death position, spawns 0.2 m above it, ensures a one-item Raw Meat pickup and yellow no-shadow glow, and uses a runtime primitive if the prefab is null. Its prompt is `Press E to take Raw Meat`. The cave beam remains hidden until pickup.
- **Death and respawn:** One persistent manager is built as a root object by the Act 1 builder. Act flow death handlers and the Act 1 lethal path delegate to it. The full-screen overlay pauses via UIInputState and supports its button or Enter. Respawn target is `max(1, currentAct - 2)`. Checkpoints snapshot act, spawn, GameStateManager progress and inventory. Respawn reloads Island_Act1, then restores the target checkpoint after scene startup; scene-owned boar/meat/fire/crate state is reset by reload. Health and stamina restore full, then the Act 1 fall sequence applies 50% as before.
- **Checkpoint choice:** Act 1 captures the initial crash-site player position; Act 2 captures Range Post 2 after starter gear is applied; Act 3 captures 8 m from BearClearing; Act 4 captures 8 m from UniversityAnchor; later acts use their entered player position.
- **Testing menu/audit:** Added `LastSignal/Test Death`; Act 3 Audit now logs hit/wake state, ground delta, capsule center/height and attack cooldown.

## Remaining verification

- Unity Editor compilation and runtime execution were unavailable. Verify the new manager's overlay, reload timing, checkpoint content, crosshair/muzzle alignment, boar ray visibility/attack cadence, grounded drop placement, and Act 3 Audit output in Unity. No scene asset was edited directly.

## First-read findings and causes

| Item | Files and behavior read | Cause found | Planned change |
|---|---|---|---|
| 1. Boar behavior | `BoarAI.TakeDamage`, `WanderState`, `AlertState`, `ChargeState`; `Act3IslandFlowManager.KeepBoarObjectiveCurrent` | The boar detects sprint/noise and nearby players before a bolt; its first bolt only enters Alert before a later state tick charges. The Act 3 red beam tracks boar activation only and never checks distance or line of sight. Three-hit death is already present. | Make pre-hit behavior slow and player-agnostic; first bolt directly wakes/charges; keep the three-hit kill; dismiss the red objective once at <=40 m or visible within <=60 m. |
| 2. Aim cross | `WeaponCombatController.UpdateCrossbowAim`, `SetAiming`, `FireCrossbow`; `CrossbowBolt.Launch`; Act 2 reticle builder | The reticle only appears during RMB, and bolts launch from near the camera straight forward. No camera-centre target ray or muzzle origin is used. | Keep a small centered reticle while equipped, enlarge it while aiming, raycast from the camera centre to 200 m ignoring player colliders, and launch from a cached viewmodel muzzle toward that point. |
| 3. Boar attack | `BoarAI.ChargeState`, `PlayerVitals.TakeDamage` / `SetHealth` | Contact applies fixed generic damage through `IDamageable`; there is no explicit 1.5 s boar attack cooldown or half-current-health rule. | Cache PlayerVitals and use its `SetHealth`: first successful hit halves current health; second sets health to zero. Gate hits with a 1.5 s cooldown. |
| 4. Boar sinking | `Act3IslandSceneBuilder.BuildBoar`, `BoarAI.TryEnableAgent`, primitive child positions | The builder starts the root 0.7 m above ground to compensate for a default centered capsule, but `NavMeshAgent.Warp` snaps the root to the navmesh. Primitive legs extend about 0.67 m below that root, so they sink. | Put the root at sampled terrain height, raise geometry under a visual pivot, center the capsule at 0.65 m, and snap the root to cached terrain height at 10 Hz. |
| 5. Raw Meat | `BoarAI.DeadState`, `Act3IslandSceneBuilder.BuildRawMeatPrefab`, `PickupItem`, `PlayerInteractor`, `Act3IslandFlowManager` | Death spawns only if a prefab loads and uses a fixed clearing drop point, not the death position. The builder fallback is a small cube, the trigger has no 2 m reach, and the prompt is the generic `E - Take Raw Meat`. The existing Act 3 flow already changes to the cave objective when Raw Meat enters inventory. | Spawn at the death point, ground it by raycast/terrain sample, ensure a one-item pickup with a roughly 2 m trigger and small yellow glow, and show `Press E to take Raw Meat`. Keep the existing inventory-driven cave hand-off. |
| 6. Death and respawn | `PlayerVitals.onDied`, Act 1/2/3/4 flow death handlers, trap lethal path, `GameStateManager`, `SimpleInventory` | Existing flow handlers show old panels and reload after a timer. There is no persistent checkpoint of act, position, flags, or inventory, and inventory contents are private with no snapshot API. | Add one persistent DeathRespawnManager and UI from the Act 1 builder, checkpoint snapshots, Enter/button respawn, and scene reload plus checkpoint restore. Route death and lethal traps through the manager. |

## Decisions

- Checkpoint locations are the first objective areas: Act 1 crash-site player spawn, Act 2 Range Post 2 `(706, 780)`, Act 3 BearClearing `(930, 1185)`, and Act 4 UniversityAnchor `(1000, 1350)`. Later acts without a dedicated island objective use their entered position.
- Respawn target is `max(1, CurrentAct - 2)`. Health and stamina restore to full at the checkpoint. For Act 1, the restarted tree-fall sequence then sets them to 50%, matching the story start.
- Reload `Island_Act1` and reapply the in-memory checkpoint after scene initialization. This resets scene-owned state safely: the boar returns, dropped Raw Meat disappears, the bonfire is off, and the crate is refilled. `GameStateManager` and the manager/checkpoint data persist across the reload.

## Unity verification status

- Source inspection completed before implementation. Unity compilation, combat/aim checks, and scene reload tests require the Unity Editor and will be reported after implementation.

## First-read findings and causes

| Item | Files and behavior read | Cause found | Planned change |
|---|---|---|---|
| 1. HUD bars | `Act1SceneBuilder.CreateUi`, `Act2SceneBuilder.CreateUi` / `AdoptUi`, `PlayerVitals.RefreshBars` | Both builders create 280 x 18 bars. Act 1 creates labels, but the Act 2 standalone UI path does not, and its backgrounds are translucent. `PlayerVitals` already uses one `RefreshBars` method from health/stamina setters and Update. | Set shared sizing constants to 320 x 32, near-black backgrounds, red/yellow fills, clear labels; preserve one refresh path and make every stamina mutation refresh it. |
| 2. Map | `MapUI` viewport creation, whole-map toggle, corner-map creation and player-symbol creation; both builders' `MapArea` sizes | Builders create a 760 x 760 map. MapUI has fixed blue dot/outline/shadow sizes (22/30/38 px) and large-map symbol (80 x 94 px). | Use shared MapUI constants to enlarge the viewport about 25%, increase both player symbols about 1.5x, keep the white outline and player symbol on top. |
| 3. Fall | `Act1FlowManager.HandleLanded`, `PlayerVitals.SetHealthAndStaminaPercent` and `RefreshBars` | The fall already sets health and stamina to 50%; the refresh method is called by the setter. Its visual confirmation is blocked by the undersized, low-contrast bars. | Keep the existing 50% fall values and ensure all bar changes refresh through `RefreshBars`; audit the resulting fill amounts in Act 2 Audit. |
| 4. Act 2 objective flow | `Act2IslandFlowManager` phases, proximity checks, `SetPhase`, `Act1FlowManager.HandleMap`, `Act2SceneBuilder` map markers/zones/wiring | Act 2 starts in `Road` with a tank beam/objective and waits for an 18 m tank reach before showing Range Post 2. Reaching the post transitions to `GetWeapon`, which puts a second beam on the crate. The builder also wires the `Blocked Road` map label to the tank zone. | Replace the phases with `GoToPost2 -> GetItems -> Done`; start at Range Post 2 and transition within 6 m, clear the beam/map objective on arrival, retain the visible post marker, and show only the requested crate hint. Keep tank as a prop and correct the blocked-road marker target. |
| 5. Act 2 Audit and hand-off | `Act2SceneBuilder` menu items and `Act1FlowManager` hand-off text | No Act 2 Audit menu exists. The Act 1 hand-off and fallback objective text still instruct the player to pass/reach the tank. | Add an Act 2 audit for phase, tank objective/beam absence, post objective and marker, crate objective/beam absence, and 50% bar values. Update hand-off text to direct the player to Range Post 2. |

## Decisions

- Use `Range Post 2` at the existing builder coordinate `(706, 780)` as the Act 2 objective and reveal its map marker when Act 2 begins.
- Keep the tank visible as decoration. Do not use it as an objective, zone activation center, beam target, or map marker.
- On reaching Range Post 2 within 6 m, clear the beam and map objective. The post remains a known point-of-interest marker; the crate gets no beam or map objective.
- Preserve the fall's existing 50% health and stamina values.

## Implemented changes

- HUD bars are 320 x 32 px with opaque near-black backgrounds, red health fill, yellow stamina fill, and bold labels. Both Act 1 and Act 2 builders set these values, including when Act 2 adopts an existing Canvas. `PlayerVitals.RefreshBars` remains the single fill update method. `Act1FlowManager.HandleLanded` continues to set both values to 50%; Act 2 Audit logs their values and whether both fills are at 50%.
- The large map viewport is 950 x 950 px (from 760 x 760, a 25% increase). Corner-map player dot/white outline/shadow sizes are 33/45/57 px (from 22/30/38); large-map player symbol is 120 x 141 px (from 80 x 94). Both map render paths keep the player marker on top.
- Act 2 now starts at `GoToPost2`, shows a yellow beam and map objective at the Range Post 2 marker `(706, 780)`, and reveals that marker. At 6 m it enters `GetItems`, clears the beam and map objective, and shows only `Open the crate (E) and take the Crossbow, Bolts and Lighter.` Completion still requires all three existing inventory item names.
- The tank remains a visible prop. Its dedicated story-locked zone/target was removed; only the Range Post 2 zone is unlocked. The `Blocked Road` marker now points to the actual Blocked Road location. Act 1 hand-off text directs the player to Range Post 2.
- Added `LastSignal/Act 2 Audit`: it reports phase, tank objective/marker wiring, Blocked Road marker target, Range Post 2 marker and beam, crate beam/map objective, and health/stamina values/fills.

## Unity steps

1. Pull `origin/rebuild/main-line`, create/use `feat/polish-combat-respawn`, then open the project in Unity.
2. Run `LastSignal/Build Act 1 on Island`. This builder saves Act 1 and chains the Act 2 and Act 3 island builders.
3. Enter Play Mode. After the tree fall, verify both bars are half full and red/yellow over black. Read the map to hand off into Act 2, then run `LastSignal/Act 2 Audit`; expect `phase=GoToPost2`, a Range Post 2 marker and beam, and no tank marker/objective.
4. Walk within 6 m of Range Post 2 and run the audit again; expect `phase=GetItems`, no active beam, no crate map objective, and the exact crate hint. Take the Crossbow, Crossbow Bolts, and Lighter and verify Act 2 completes.

## Verification status

- Unity Editor compilation and menu execution were not available in this workspace. Bar colors/size, 50% visual fill after the fall, map sizing/marker layering, and the in-game objective transitions still need the listed Unity runs.
