# LAST SIGNAL — Art & Animation Handoff Guide

## Project Setup
- **Unity Version:** `6000.6.11f1` (Unity 6, Universal Render Pipeline / URP)
- **Active Scene (Build Index `0`):** `Assets/_Project/Scenes/IslandVerticalSlice.unity`
- **Backup Prototype Scene:** `Assets/prototype.unity` (do not use for final art pass)

## Folder Convention
Place all new 3D models, textures, materials, animations, VFX, and audio under:

```text
Assets/_Project/Art/
├── Models/
├── Materials/
├── Textures/
├── Animations/
├── Audio/
└── VFX/
```

Shared greybox URP Lit materials currently live in `Assets/_Project/Materials/` and gameplay C# scripts live in `Assets/_Project/Scripts/`.

## Rule for Swapping Greybox Meshes (`Visual` Child Pattern)
All interactive props separate **logic/physics (parent)** from **meshes/materials (`Visual` child)**:

- `Stick` (`Visual`)
- `Vine` (`Visual`)
- `World/Zone2_GuardPost/Machete` (`Visual`)
- `World/Zone3_JungleCamp/OvergrownVines` (`Visual` containing greybox branches)
- `World/Zone3_JungleCamp/Radio Battery` (`Visual`)
- `World/Zone4_UniversityComms/RadioConsole` (`Visual`, plus sibling `RadioIndicator` wired to `RadioBeacon`)

**Important:**
1. **Only replace or edit the `Visual` child GameObject** (or swap meshes/prefabs inside `Visual`).
2. **Do NOT delete, rename, or remove components from the parent GameObject**—parent transforms, `BoxCollider`s, `PickupItem`, `ObstacleBarrier`, `RadioBeacon`, and Inspector references on `MissionFlowManager` / `Canvas` depend on the parent objects staying intact.
3. On `RadioConsole`, keep `RadioIndicator` (or re-assign `RadioBeacon -> Indicator Renderer` in the Inspector if you replace the indicator mesh) so the beacon light turns green on activation.

## Inspector Animation, Sound & VFX Hooks (`UnityEvent`)
No C# edits are needed to trigger animations, audio clips, or particle systems on key gameplay events:

| Component | Location | Inspector Event | Fires When |
|---|---|---|---|
| `PickupItem` | `Stick`, `Vine`, `Machete`, `Radio Battery` | `onPickup` | Player presses **E** to pick up the item *(note: parent is destroyed immediately after)* |
| `PlayerInjuryStatus` | `PlayerArmature` | `onSplintCrafted` | Player presses **C** with `Stick` + `Vine` to craft the Arm Splint |
| `ObstacleBarrier` | `World/Zone3_JungleCamp/OvergrownVines` | `onBarrierCleared` | Player presses **E** with `Machete` to clear the vines |
| `RadioBeacon` | `World/Zone4_UniversityComms/RadioConsole` | `onSignalTransmitted` | Player presses **E** with `Radio Battery` to send the Rescue Signal |

## Playtest Controls (`IslandVerticalSlice.unity`)
- **Move / Sprint:** `WASD` / `Shift` (sprint disabled until Arm Splint is crafted)
- **Interact / Pick Up:** `E`
- **Craft Arm Splint:** `C` (once `1 Stick` and `1 Vine` are collected)
- **Restart after Win:** `R`
