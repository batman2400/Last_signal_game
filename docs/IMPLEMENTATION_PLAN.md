# LAST SIGNAL — Sprint & Implementation Plan

> **Navigation:** [README](../README.md) · [Story & GDD](STORY_GDD.md) · [Architecture](ARCHITECTURE.md) · [Art & Animation Handoff](../HANDOFF.md)

## 1. Deadlines & Rubric Priorities

- **Round 1 Submission Cutoff:** **10 Dec 2026, 12:00 AM SLST** (title, short description, public GitHub repo, gameplay demo video).
- **Top 6 Finalists & Round 2 Start:** **13 Dec 2026, 6:00 PM SLST**.
- **Finale & Interactive Expo:** **17 Dec 2026, 9:00 AM – 5:00 PM SLST** (University of Kelaniya, Dharmaloka Hall).

| Judging Criterion | Concrete Deliverable Focus |
|---|---|
| **1. Game AI Systems** | Real `NavMeshSurface` + `NavMeshAgent` FSMs for Forest Animals, Cannibal packs (with chase leash), and Mutilated Bear boss |
| **2. Architecture & Engineering** | `IInteractable`, `EnemyStateMachine`, `GameStateManager`, `Visual` child separation, Inspector `UnityEvent`s, clean Git commits |
| **3. UX/UI & Polish** | `1920×1080` uGUI/TMP HUD, Map (`M`), Compass, Injury/Damage Vignette, Boss HP bar, Start/Pause/Win menus, SFX |
| **4. Deployment & Packaging** | Reproducible Windows 64-bit `.exe` build (`Builds/LastSignal/LastSignal.exe`), zero Console errors, clean README & licenses |

### Team Split

- **Gameplay Programmer:** All C# systems, AI FSMs, uGUI/TMP HUD, scene triggers, greybox playability across Acts 1–4, Windows `.exe` build, Git integration.
- **Art & Animation Teammates:** First-person hand/weapon viewmodels (no full-body player rig needed), NPC/creature models & rigs, animations, URP materials/1K–2K textures, lighting & audio polish (swapping `Visual` children and wiring `UnityEvent` hooks).

---

## 2. Sprint Schedule (Nov 29 – Dec 9, 2026 + Round 2)

### Done (Nov 29 – Dec 1) — Foundation & Vertical Slice

- [x] Unity 6 LTS (`6000.6.11f1`) URP project initialized with New Input System, Cinemachine, uGUI/TMP, and Unity CLI `1.1.0` + `com.unity.pipeline 1.0.1` (port `7800`).
- [x] GitHub repository (`https://github.com/batman2400/Last_signal_game`) configured with Unity `.gitignore`.
- [x] Core prototype scripts built & pushed: `IInteractable`, `SimpleInventory`, `PickupItem`, `PlayerInteractor` (center-screen `Physics.SphereCast` + `Crosshair`), `ObjectiveManager`, `PlayerInjuryStatus` (`FirstPersonController`), `ObstacleBarrier`, `RadioBeacon`, `MissionFlowManager`.
- [x] Working First-Person (FPP) vertical slice (`Assets/_Project/Scenes/IslandVerticalSlice.unity`) with reusable `Assets/_Project/Prefabs/FPP_Player.prefab`, `6×6` uGUI `Canvas/Crosshair`, `Visual` child pattern, and initial `UnityEvent` hooks.

### Sprint 1 (Dec 1 – Dec 2) — Act 1 Greybox (`Act1_Forest.unity`)

- [ ] Install `com.unity.ai.navigation` (`NavMeshSurface`) and scaffold shared `Core/` (`GameStateManager`, `PlayerVitals`, `GameUIController`, `SimpleSfxPlayer`, `CutsceneSequenceController`).
- [ ] Build `Act1_Forest.unity` greybox terrain + NavMesh + day/night lighting controller.
- [ ] Implement tree-mounted plane seat wake-up, unbuckle (`onUnbuckled`), ground fall (`onLanded`), broken arm debuff (red screen vignette, pain SFX, reduced speed, sprint disabled).
- [ ] Place Guard Post with all **6 items** (`Map`, `Compass`, `Instruction Book`, `Painkillers`, `Water Bottle`, `Chocolates`).
- [ ] Gate Arm Splint recipe (`Stick` + `Vine`) behind reading `Instruction Book`; heal broken arm upon crafting.
- [ ] Activate gradual Health & Stamina drain after reading `Map`; wire Map (`M`) + Compass HUD and canned food/consumable vitals restoration.
- [ ] Implement **Forest Animal AI** (`Wander → Flee → Dead`, meat drop) + hunt objective before nightfall.
- [ ] Place hidden **Vietnamese pitfall traps** (triggers `onTrapTriggered` and restarts `Act1_Forest.unity`) + safe fenced **Army Camp** stick collection and campfire objective → advance to Act 2.

### Sprint 2 (Dec 3 – Dec 4) — Act 2 (`Act2_University.unity`) & Act 3 (`Act3_Ambush.unity`)

- [ ] **Act 2 (`Act2_University.unity`):**
  - [ ] Greybox wilderness approach guided by Map/Compass to the abandoned University.
  - [ ] Implement Generator + Fuel + Power Switch puzzle to restore facility lighting and doors.
  - [ ] Build grim interior storytelling zones (blood trails, broken containment tanks, prison cells) leading to the Communication Control Center.
  - [ ] Inspect broken comms rigs → trigger Map update with crash-site coordinates → advance to Act 3.
- [ ] **Act 3 (`Act3_Ambush.unity`):**
  - [ ] Greybox crash zone with crashed planes and parents' bodies + `Shovel` pickup + grave-digging cutscene beat (`onGraveDug`).
  - [ ] Add surviving **Lady Captain** NPC and nightfall camp sequence (shared food + tastefully staged intimate beat via `CutsceneSequenceController`).
  - [ ] Implement arrow ambush (`onAmbushStarted`) + **Cannibal NavMesh FSM AI** (`Idle/Feed → Alert → Chase with maxLeashDistance reset → Attack → Dead`).
  - [ ] Implement `WeaponCombatController` (`Crossbow` + `Machete`) so player flees beyond leash, gears up, returns, and eliminates cannibals feeding on the pilot → advance to Act 4.

### Sprint 3 (Dec 5 – Dec 6) — Act 4 (`Act4_Endgame.unity`) & End-to-End Chaining

- [ ] Build `Act4_Endgame.unity` Weapon Center unlocking **Firearms**, **Tactical Suit** armor upgrade, **Grenades** (physics AoE + stagger), and **Working Communication Device**.
- [ ] Implement enemy encounters along the return route to the University.
- [ ] Implement **Mutilated Bear Boss AI** (`Patrol → Roar/Aggro → Charge/Swipe → Stagger on Grenade → Dead`) + Boss HP Bar UI (`onBossDefeated`).
- [ ] Wire final University Comms Center device installation (`onSignalTransmitted`) → rescue call to Australian Government → **Finale Win Screen**.
- [ ] Polish `GameStateManager` (`DontDestroyOnLoad`) Act 1 → 2 → 3 → 4 transitions plus Start, Pause (`Esc`), Game Over/Restart, and Win menus.

### Sprint 4 (Dec 7 – Dec 8) — Art, Animation, Lighting, URP & Audio Pass

- [ ] Art/Animation teammates replace `Visual` child greybox meshes across Acts 1–4 with final `.fbx`/`.glb` models, first-person hand/weapon viewmodels, and NPC/creature Mixamo animations.
- [ ] Wire Animator triggers, particle VFX, and real `AudioClip`s to `UnityEvent` hooks and `SimpleSfxPlayer`.
- [ ] Sculpted Terrain, URP Global Volume (ACES Tonemapping, Bloom, Vignette), 80–90m soft shadows, and 1K–2K texture optimization check on RTX 3050 (6 GB VRAM).
- [ ] Audit and complete the **Third-Party Asset Credits & Licenses** table in [README.md](../README.md).

### Sprint 5 (Dec 9) — QA, Windows Build & Round 1 Submission

- [ ] Full 4-Act end-to-end QA playthrough (including Act 1 trap reload, Act 3 leash escape, Act 4 Boss grenade stagger, and Win screen).
- [ ] Verify **zero** Console errors or warnings that break gameplay.
- [ ] Build Windows 64-bit standalone executable (`Builds/LastSignal/LastSignal.exe`) and smoke-test the `.exe` directly.
- [ ] Capture gameplay demo video highlighting AI systems, survival loop, and 4-act narrative beats.
- [ ] Tag/verify clean public `main` branch on GitHub and submit GAMORA Round 1 before **10 Dec 2026, 12:00 AM SLST**.

### Round 2 Polish Window (Dec 13 – Dec 17, if Shortlisted in Top 6)

- [ ] Tune AI responsiveness, boss telegraphing, audio mix, and booth demo flow (quick-jump / clean reset between expo visitors).
- [ ] Prepare pitch & live playable build for **17 Dec 2026 (9:00 AM – 5:00 PM SLST)** at Dharmaloka Hall.

---

## 3. Round 1 Submission Checklist

- [ ] Project title & short description finalized
- [ ] Public GitHub repository (`https://github.com/batman2400/Last_signal_game`) clean and up to date
- [ ] Gameplay demo video recorded and uploaded
- [ ] Windows 64-bit `.exe` built and verified error-free
- [ ] Third-Party Asset Credits & Licenses table 100% filled in [README.md](../README.md)
- [ ] AI & Development Tool Disclosure + Expo Content Compliance verified
