# LAST SIGNAL

**3D First-Person (FPP) Story-Driven Survival Adventure** built for **GAMORA 2026** (*SESA × IEEE SB UOK — Gaming Buildathon & Interactive Expo*, University of Kelaniya, Dharmaloka Hall).

Stranded after a catastrophic plane crash in hostile wilderness, you must survive a broken arm and hidden traps, uncover dark secrets inside an abandoned university, endure a deadly ambush, and fight through a mutated apex predator to transmit a final rescue signal to the Australian Government.

---

## Documentation Suite

| Document | Purpose |
|---|---|
| [Story & Game Design Document](docs/STORY_GDD.md) | Full 4-Act progression, mechanics, items, encounters, and expo content staging |
| [Technical Architecture](docs/ARCHITECTURE.md) | 4-scene structure, `Visual` child pattern, `UnityEvent` hooks, Core C# & NavMesh FSM AI systems |
| [Sprint & Implementation Plan](docs/IMPLEMENTATION_PLAN.md) | Dec 1–9 Round 1 sprint roadmap, Dec 13–17 Round 2 polish window, and submission checklist |
| [Art & Animation Handoff Guide](HANDOFF.md) | Unity setup, Git/asset rules, `Visual` mesh-swap workflow, Inspector hooks, and shopping list |

---

## GAMORA 2026 Competition Context

- **Event:** GAMORA Gaming Buildathon & Interactive Expo — University of Kelaniya (Dharmaloka Hall)
- **Repository:** `https://github.com/batman2400/Last_signal_game`

### Competition Schedule (SLST)

| Milestone | Date & Time (SLST) | Deliverables |
|---|---|---|
| **Round 1 Deadline** | **10 Dec 2026, 12:00 AM** | Title, short description, public GitHub repo, gameplay demo video |
| **Top 6 Finalists & Round 2 Start** | **13 Dec 2026, 6:00 PM** | Shortlist announcement & final polish sprint begins |
| **Buildathon Finale & Expo** | **17 Dec 2026, 9:00 AM – 5:00 PM** | Live playable booth demo & final judging at Dharmaloka Hall |

### Judging Rubric Alignment

1. **Game AI Systems:** Real `NavMeshAgent` + Finite State Machine (`EnemyStateMachine` / `AIState`) powering Forest Animals (`Wander → Flee → Dead`), Cannibal packs (`Idle/Feed → Alert → Chase with leash reset → Attack → Dead`), and the **Mutilated Bear** boss (`Patrol → Roar/Aggro → Charge/Swipe → Stagger → Dead`).
2. **Architecture & Software Engineering:** Decoupled C# interfaces (`IInteractable`) and `UnityEvent` hooks, `Visual` child separation for zero-conflict art swaps, modular ScriptableObject/component design, 4-scene isolation, and clean Git history.
3. **UX/UI & Polish:** Responsive `1920×1080` uGUI + TextMeshPro HUD, interactive Map (`M`), Compass, Injury/Damage Vignette, Boss HP bar, procedural/clip SFX feedback, and Start / Pause / Win menus.
4. **Deployment & Packaging:** Stable Windows 64-bit `.exe` build (`Builds/LastSignal/LastSignal.exe`), complete documentation, and zero Console errors.

---

## Tech Stack & Hardware Target

- **Engine:** Unity 6 LTS (`6000.6.11f1`) — Universal Render Pipeline (`URP 17.6.0`)
- **Language & Input:** C#, Unity New Input System (`1.20.1`)
- **UI & Camera:** uGUI (`2.6.0`) + TextMeshPro *(never UI Toolkit)*, Cinemachine (`6.6.0`) eye-level First-Person camera + center-screen `Crosshair` (`6×6` uGUI dot)
- **AI & Tooling:** Unity AI Navigation (`NavMeshAgent` + `NavMeshSurface`), Unity CLI `1.1.0` + `com.unity.pipeline 1.0.1` (port `7800`)
- **Lead Dev Hardware Target:** 16 GB RAM, NVIDIA RTX 3050 (6 GB VRAM) — sculpted Unity Terrain, URP Global Volume (ACES Tonemapping, Bloom, Vignette), 80–90m soft shadows, particle VFX, and 1K–2K textures.

### Team Ownership Split

| Role | Responsibilities |
|---|---|
| **Gameplay Programmer** | C# mechanics, NavMesh FSM AI, uGUI/TMP HUD, scene triggers, greybox playability, Windows build, Git integration |
| **Art & Animation Teammates** | First-person hand/weapon viewmodels (no full-body player rig needed), NPC/creature models & rigs, animations, URP materials/1K–2K textures, lighting & audio polish via `Visual` children and `UnityEvent` hooks |

---

## 4-Act Overview & Current Baseline (`main`)

1. **Act 1 — Wake Up & First Night Survival (`Act1_Forest.unity`):** Unbuckle from a tree-trapped plane seat, survive a broken arm, loot the Guard Post, craft an Arm Splint, manage draining vitals, hunt wildlife, dodge Vietnamese pitfall traps, and light a campfire in the Army Camp.
2. **Act 2 — Exploration & University (`Act2_University.unity`):** Navigate to the abandoned University, restore generator power, explore grim containment/prison storytelling zones, and update the Map from broken comms equipment.
3. **Act 3 — Parents, Pilot & Ambush (`Act3_Ambush.unity`):** Locate the crash zone and parents' bodies, dig a grave, camp with the surviving Lady Captain, survive a nightfall Cannibal ambush using chase-leash stealth/flight, and eliminate the pack with `Crossbow` + `Machete`.
4. **Act 4 — Endgame (`Act4_Endgame.unity`):** Gear up at the Weapon Center (firearms, Tactical Suit, Grenades, working Comms Device), defeat the **Mutilated Bear** boss, and broadcast the rescue call to the Australian Government.

### Existing Baseline on `main`

- **Scripts (`Assets/_Project/Scripts/`):** `IInteractable.cs`, `SimpleInventory.cs`, `PickupItem.cs`, `PlayerInteractor.cs` (center-screen `Physics.SphereCast`), `ObjectiveManager.cs`, `PlayerInjuryStatus.cs` (`FirstPersonController`), `ObstacleBarrier.cs`, `RadioBeacon.cs`, `MissionFlowManager.cs`
- **Player Prefab:** `Assets/_Project/Prefabs/FPP_Player.prefab` (reusable Starter Assets `PlayerCapsule` + eye-level `PlayerFollowCamera` / `MainCamera` rig for Acts 1–4)
- **Scenes:**
  - `Assets/_Project/Scenes/IslandVerticalSlice.unity` — working playable FPP proof-of-concept vertical slice (Build Index `0`)
  - `Assets/prototype.unity` — early backup prototype scene

---

## Getting Started & Build

### Local Setup

```bash
git clone https://github.com/batman2400/Last_signal_game.git
```

1. Open the cloned folder in **Unity Hub** using exact editor version **`6000.6.11f1`** (do not upgrade).
2. Open `Assets/_Project/Scenes/IslandVerticalSlice.unity` (or the target Act scene) and press **Play**.
3. **Current Vertical Slice Controls:** `WASD` Move, `Mouse` Look (FPP), `Shift` Sprint (unlocked after Arm Splint), `E` Interact / Pick Up (aim center crosshair at target), `C` Craft Arm Splint, `R` Restart after Win.

### Windows 64-Bit Build Output

- **Target Platform:** Windows (`x86_64`) via **File → Build Profiles → Windows**
- **Executable Path:** `Builds/LastSignal/LastSignal.exe` *(excluded from Git via `.gitignore`; attached to GitHub Releases / Round 1 submission)*
- **Validation Gate:** Full 4-Act playthrough with **zero** Console errors or missing script references.

---

## Compliance & Disclosures

### Third-Party Asset Credits & Licenses

> Teammates: log **every** imported third-party 3D model, texture, animation, audio clip, and VFX pack below before Round 1 submission.

| Asset / Package | Author / Source | License | Usage in Project |
|---|---|---|---|
| **Unity Starter Assets — First Person Character Controller** | Unity Technologies | Unity Companion License | Base 1st-person character controller (`FirstPersonController`) & locomotion |
| **EmbersStorm — Free Piper M350 Plane** | EmbersStorm (Unity Asset Store) | Standard Unity Asset Store EULA | Crashed aircraft / wreckage prop |
| **TextMesh Pro (Essential Resources)** | Unity Technologies | Unity Companion License | Crisp `1920×1080` uGUI HUD & menu typography |
| *Pending — Act 1–4 Environment & Props Pack* | *TBD (Poly Haven / Kenney / Asset Store)* | *CC0 / CC-BY / Standard EULA* | *Forest terrain, Guard Post, University, Weapon Center* |
| *Pending — Character, Cannibal & Bear Rigs/Animations* | *TBD (Mixamo / Sketchfab / Asset Store)* | *CC0 / CC-BY / Standard EULA* | *NPCs, enemies, Mutilated Bear boss* |
| *Pending — SFX & Ambience Pack* | *TBD (Freesound / Sonniss / Kenney)* | *CC0 / CC-BY* | *Weapon, injury, UI, and environment audio* |

### AI & Development Tool Disclosure

- **AI-Assisted Tooling:** AI assistants were used during development for planning, C# code scaffolding/refactoring, technical documentation authoring, and Unity editor/CLI automation (`com.unity.pipeline`).
- **Human Team Authorship:** Core creative direction, 4-act narrative design, gameplay pacing, system architecture decisions, level greyboxing, visual assembly, playtesting, and final verification are authored and owned by the team.

### Expo Code of Conduct & Content Staging

- **LAST SIGNAL** depicts survival horror and gritty environmental storytelling (Act 2 containment/prison cells, Act 3 crash aftermath and ambush).
- Mature narrative moments—specifically the Act 3 camp sequence with the Lady Captain—are **tastefully staged via cinematic camera framing, fade/cutaway transitions, and cutscene hooks** with zero explicit content, ensuring full compliance with the **University of Kelaniya GAMORA Expo Code of Conduct**.
