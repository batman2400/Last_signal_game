# LAST SIGNAL — Art & Animation Teammate Handoff Guide

> **Navigation:** [README](README.md) · [Story & GDD](docs/STORY_GDD.md) · [Architecture](docs/ARCHITECTURE.md) · [Implementation Plan](docs/IMPLEMENTATION_PLAN.md)

This guide keeps the Gameplay Programmer and Art/Animation teammates synced on Unity versions, Git hygiene, scene safety, `UnityEvent` hooks, and asset specs.

---

## 1. Exact Unity Setup & First-Open Instructions

- **Exact Unity Version:** **`6000.6.11f1`** (Unity 6 LTS, Universal Render Pipeline / URP). **Do NOT upgrade** the editor version when opening the project.
- **Clone Repository:**
  ```bash
  git clone https://github.com/batman2400/Last_signal_game.git
  ```
- **First Open:**
  1. In **Unity Hub**, click **Add → Add project from disk** and select the cloned `Last_signal_game` folder.
  2. Confirm the version column reads `6000.6.11f1`, then open the project (first import takes 2–5 minutes while `Library/` builds locally).
  3. Open `Assets/_Project/Scenes/IslandVerticalSlice.unity` (current Build Index `0` PoC; `Assets/prototype.unity` is a backup — do not use for final art).
  4. Target 4-Act scenes as they come online: `Act1_Forest.unity`, `Act2_University.unity`, `Act3_Ambush.unity`, `Act4_Endgame.unity`.

---

## 2. Git, `.gitignore` & Large Asset Rules

- **Never commit** generated/local folders: `Library/`, `Temp/`, `Obj/`, `Build/`, `Builds/`, `Logs/`, `UserSettings/`, `.vs/`, `.vscode/`, or `*.csproj` / `*.slnx` (already excluded in `.gitignore`).
- **Never commit asset packs > 50 MB directly to Git:** Share large raw packs or Unity Asset Store downloads via **Google Drive** and extract them locally into `Assets/ThirdParty/` (or keep raw source `.blend`/`.psd` files out of the Unity repo).
- **Avoid `.unity` Scene Merge Conflicts:**
  - Never edit a `.unity` scene at the same time as another teammate—coordinate in team chat before opening a shared scene, or build self-contained **Prefabs** under `Assets/_Project/Prefabs/` for the programmer to place.
  - Always `git pull --rebase` before starting work and commit clean, descriptive chunks.

### Folder Convention

```text
Assets/
├── _Project/
│   ├── Art/
│   │   ├── Models/
│   │   ├── Materials/
│   │   ├── Textures/
│   │   ├── Animations/
│   │   ├── Audio/
│   │   └── VFX/
│   ├── Materials/          # Shared greybox URP Lit materials
│   ├── Prefabs/            # FPP_Player.prefab + final art-swapped prefabs
│   ├── Scenes/             # IslandVerticalSlice + Act1..Act4
│   └── Scripts/            # Owned by Gameplay Programmer
└── ThirdParty/             # Large external packs (via Google Drive / Store)
```

---

## 3. Golden Rule — Never Delete Parent Gameplay Objects (`Visual` Child Pattern)

All interactive props, pickups, NPCs, traps, barriers, and enemies separate **logic/physics (parent)** from **meshes/materials (`Visual` child)**:

1. **ONLY replace, edit, or swap meshes/prefabs inside the `Visual` child GameObject.**
2. **Do NOT delete, rename, or remove components from the parent GameObject** — parent transforms, `BoxCollider`s, `NavMeshAgent`s, scripts (`PickupItem`, `ObstacleBarrier`, `RadioBeacon`, AI scripts), and Inspector references on `MissionFlowManager` / `Canvas` depend on the parent objects staying intact.
3. On `RadioConsole` in `IslandVerticalSlice.unity`, keep sibling `RadioIndicator` (or re-assign `RadioBeacon → Indicator Renderer` in the Inspector if replaced) so the beacon light turns green on activation.

### Current Greybox Props in `IslandVerticalSlice.unity`

| Parent GameObject Path | Replaceable Child | Notes |
|---|---|---|
| `Stick` | `Visual` | Pickup prop |
| `Vine` | `Visual` | Pickup prop |
| `World/Zone2_GuardPost/Machete` | `Visual` | Pickup prop |
| `World/Zone3_JungleCamp/OvergrownVines` | `Visual` | Contains greybox branches |
| `World/Zone3_JungleCamp/Radio Battery` | `Visual` | Pickup prop |
| `World/Zone4_UniversityComms/RadioConsole` | `Visual` | Keep sibling `RadioIndicator` wired to `RadioBeacon` |

*This exact same `Parent → Visual` rule applies across `Act1_Forest.unity`, `Act2_University.unity`, `Act3_Ambush.unity`, and `Act4_Endgame.unity`.*

---

## 4. Inspector Animation, Sound & VFX Hooks (`UnityEvent`)

No C# edits are needed to trigger animations, `AudioClip`s, or `ParticleSystem`s on gameplay events—wire them directly in the Inspector:

### Currently Wired in `IslandVerticalSlice.unity`

| Component | Location | Inspector Event | Fires When |
|---|---|---|---|
| `PickupItem` | `Stick`, `Vine`, `Machete`, `Radio Battery` | `onPickup` | Player presses `E` to pick up the item *(note: parent is destroyed immediately after)* |
| `PlayerInjuryStatus` | `FPP_Player/PlayerCapsule` (`FPP_Player.prefab`) | `onSplintCrafted` | Player presses `C` with `Stick` + `Vine` to craft the Arm Splint |
| `ObstacleBarrier` | `World/Zone3_JungleCamp/OvergrownVines` | `onBarrierCleared` | Player presses `E` with `Machete` to clear the vines |
| `RadioBeacon` | `World/Zone4_UniversityComms/RadioConsole` | `onSignalTransmitted` | Player presses `E` with `Radio Battery` to send the Rescue Signal |

### Full 4-Act `UnityEvent` Hooks (Acts 1–4)

| Event Hook | Trigger Moment | Suggested Art / Audio Wiring |
|---|---|---|
| `onUnbuckled` | Player unbuckles from tree plane seat (Act 1) | Seatbelt click SFX, strap release anim |
| `onLanded` | Player hits forest ground & breaks arm (Act 1) | Impact thud/pain SFX, dust VFX, injured idle anim |
| `onTrapTriggered` | Player falls into Vietnamese pitfall trap (Act 1) | Bamboo snap SFX, foliage burst VFX |
| `onAnimalHunted` | Forest animal killed & drops meat (Act 1) | Death anim, hit SFX |
| `onGraveDug` | Player uses `Shovel` at parents' grave (Act 3) | Digging anim, dirt particle VFX, somber cue |
| `onAmbushStarted` | Arrow strikes Lady Captain; Cannibals attack (Act 3) | Arrow whoosh/impact SFX, war-cry audio, camera shake |
| `onBossDefeated` | **Mutilated Bear** HP reaches `0` (Act 4) | Roar/death anim, dramatic SFX, dust burst |

---

## 5. 3D Format, Rigging & Material Specs (RTX 3050 6 GB Target)

- **Preferred Model Formats:** `.fbx` or `.glb` (scale `1.0`, `1 unit = 1 meter`, pivot at object base/feet).
- **Player Viewmodels (First-Person / FPP):** Because **LAST SIGNAL** uses a **First-Person Perspective (`FirstPersonController`)**, **art/animation teammates only need first-person hand/weapon viewmodels for the player — no full-body player locomotion rig is required.**
- **NPC & Creature Rigs:** **Mixamo Humanoid** rigs are only needed for **Lady Captain NPC** and **Cannibals**; use a clean Generic/Humanoid rig for the **Forest Animal** and **Mutilated Bear** boss.
- **Materials & Shaders:** **URP Lit** (`Universal Render Pipeline/Lit`) only — convert any Built-in Standard materials via **Edit → Rendering → Materials → Convert Selected Built-in Materials to URP** to prevent pink shaders.
- **Texture Budget:** **1K–2K** (`1024×1024` props/weapons, `2048×2048` characters/terrain/hero buildings) to stay smooth on 16 GB RAM / RTX 3050 (6 GB VRAM).

---

## 6. Exact Asset Shopping List by Act

### Core / Shared (All Acts)
- **Player Gear & First-Person Viewmodels:** First-person hands/arms + viewmodel rigs for `Machete`, `Crossbow` (+ bolts), `Firearms` (rifle/sidearm), `Grenade`, and `Tactical Suit` sleeve/glove variant *(no full-body player locomotion rig needed)*
- **Survival Items:** `Map`, `Compass`, `Instruction Book`, `Painkillers`, `Water Bottle`, `Chocolates`, `Canned Rations`, `Stick`, `Vine`, `Arm Splint` prop, `Meat` drop
- **Environment Foliage:** Modular temperate/tropical forest trees, bushes, rocks, ground clutter, skybox/ambient audio

### Act 1 — Forest Survival (`Act1_Forest.unity`)
- Detached **Plane Seat** prop (for tree mount) + fuselage debris (`EmbersStorm - Free Piper M350 Plane` already imported)
- **Guard Post** wooden hut/watchtower + table/crate props for the 6 starting items
- **Forest Animal** (deer/boar/stag with Idle, Walk, Run/Flee, Death anims)
- **Vietnamese Pitfall Trap** (camouflaged foliage cover + pit/bamboo spikes)
- **Army Camp** (chain-link/wooden fence perimeter, tent, unlit & lit **Campfire** VFX + embers)

### Act 2 — Abandoned University (`Act2_University.unity`)
- Abandoned **University Campus** exterior & modular interior corridors/rooms
- **Generator**, `Fuel` jerrycan, and **Power Switch** breaker panel
- Grim storytelling props: **Blood trail decals**, **broken containment tanks**, **prison cell bars/doors**
- **Communication Control Center** desk, monitors, broken radio racks

### Act 3 — Crash Site & Ambush (`Act3_Ambush.unity`)
- Main **Crash Zone** wreckage + **parents' bodies** (covered/tasteful environmental props)
- `Shovel` pickup + freshly dug **Grave / Mound** prop
- **Lady Captain NPC** (pilot uniform, Mixamo Humanoid rig, injured/camp/collapse anims)
- Campfire prop + **Arrow** projectile prop
- **Cannibal Pack** characters (Mixamo Humanoid rig: Idle/Feed, Alert, Run/Chase, Melee/Bow Attack, Death)

### Act 4 — Endgame (`Act4_Endgame.unity`)
- **Weapon Center** bunker/armory racks (Firearms, Tactical Suit, Grenades, **Working Communication Device**)
- **Mutilated Bear Boss** (scarred/mutated bear model with Patrol, Roar, Charge, Swipe, Stagger, Death anims)
- University Comms installation slot + green/active transmission indicator & rescue radio SFX

---

## 7. Mandatory Licensing Rule

**Every single third-party asset added to the repo or Google Drive pack MUST be logged** in the **Third-Party Asset Credits & Licenses** table in [README.md](README.md) with:
1. Exact Asset / Pack Name
2. Author / Source URL
3. License Type (`CC0`, `CC-BY`, `Unity Companion License`, or `Standard Unity Asset Store EULA`)
4. Where it is used in the project

*(Never include ripped, copyrighted, or unlicensed models/audio — GAMORA judges check repository compliance.)*

---

## 8. Current Playtest Controls (`IslandVerticalSlice.unity`)

- **Move / Look / Sprint:** `WASD` / `Mouse` (First-Person) / `Shift` *(sprint disabled until Arm Splint is crafted)*
- **Interact / Pick Up:** Aim the centered `6×6` white crosshair at an object and press `E` (`Physics.SphereCast` radius `0.2m`, range `3.2m`)
- **Craft Arm Splint:** `C` *(once `1 Stick` and `1 Vine` are collected)*
- **Restart after Win:** `R`
