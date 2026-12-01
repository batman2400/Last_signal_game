# LAST SIGNAL — Story & Game Design Document

> **Navigation:** [README](../README.md) · [Architecture](ARCHITECTURE.md) · [Implementation Plan](IMPLEMENTATION_PLAN.md) · [Art & Animation Handoff](../HANDOFF.md)

## 1. High Concept

- **Title:** LAST SIGNAL
- **Genre:** 3D First-Person (FPP) Story-Driven Survival Adventure
- **Platform:** Windows 64-bit (`1920×1080`, Unity 6 URP)
- **Hook:** After your plane crashes into a remote wilderness, you wake up injured, disoriented, and hunted. Across four escalating acts, you heal your wounds, uncover an abandoned university's dark experiments, survive a brutal cannibal ambush, defeat a mutated apex predator, and transmit a rescue signal to the Australian Government.

### Core Gameplay Loop

`Explore & Navigate (Map/Compass)` → `Scavenge & Craft` → `Manage Vitals (Health/Stamina)` → `Stealth / Combat (NavMesh AI)` → `Unlock Narrative Milestone & Advance Act`

### Controls Summary

| Input | Action | Notes |
|---|---|---|
| `WASD` | Move | Speed reduced while injured (Act 1) |
| `Shift` | Sprint | Locked until Arm Splint is crafted; consumes Stamina |
| `Mouse` | First-Person Look | Eye-level `FirstPersonController` + Cinemachine view with center crosshair |
| `E` | Interact / Pick Up / Use | Aim crosshair at target (`PlayerInteractor` center-screen `SphereCast` + `IInteractable`) |
| `C` | Craft | Crafts Arm Splint (`Stick` + `Vine`) once unlocked |
| `M` | Toggle Map | Reveals landmarks, ration caches, and updated coordinates |
| `1`–`4` / Hotkeys | Consumables & Weapons | Painkillers, Water, Chocolates, Rations; Machete, Crossbow, Firearms, Grenades |
| `Left Click` / `Right Click` | Attack / Aim | Melee swing, Crossbow/Firearm fire, Grenade throw |
| `Esc` | Pause Menu | Resume, Restart Act, Quit |
| `R` | Quick Restart | Restart on death / Act 1 trap / Win screen |

### Expo Code of Conduct & Content Staging Policy

- Grim horror elements (Act 2 blood trails, containment tanks, prison cells) rely on environmental atmosphere rather than gratuitous gore.
- Act 3's emotional/intimate campfire beat with the Lady Captain (unbutton beat) is **tastefully staged using cinematic camera framing, silhouette/fade lighting, and `CutsceneSequenceController` hooks** so it remains compelling yet strictly appropriate for a public university expo at Dharmaloka Hall.

---

## 2. Full 4-Act Storyline (Strict Progression Order)

Every objective below executes in strict sequential order per scene.

### Act 1 — Wake Up & First Night Survival (`Act1_Forest.unity`)

1. **Plane Seat Wake-Up & Injury:** Player wakes up strapped into a detached plane seat lodged in a forest tree. Player unbuckles, falls to the ground, and suffers a broken arm — triggering a red screen vignette, pain SFX, reduced movement speed, and disabled sprinting.
2. **Guard Post Discovery:** Player limps to a nearby Guard Post containing **6 essential items**:
   - `Map`
   - `Compass`
   - `Instruction Book`
   - `Painkillers`
   - `Water Bottle`
   - `Chocolates`
3. **Unlock Crafting Recipe:** Player reads the `Instruction Book` → unlocks the **Arm Splint** crafting recipe (`Stick` + `Vine`).
4. **Heal Broken Arm:** Player collects `Stick` + `Vine` nearby → crafts the **Arm Splint** → broken arm heals, vignette clears, and normal movement speed + sprinting return.
5. **Map & Vitals Drain:** Player reads the `Map` → Health and Stamina begin slowly draining over time; player uses the `Map` to locate canned food and ration supplies (`Painkillers`, `Water Bottle`, `Chocolates`, `Canned Rations` restore vitals).
6. **Wilderness Hunt:** Before nightfall, the player tracks and hunts **one forest animal** (NavMesh wildlife AI drops meat).
7. **Nightfall, Traps & Army Camp:** Night falls; the player gathers sticks and lights a campfire inside the safe fenced **Army Camp** to survive the night and transition to Act 2.
   - **Hazard — Vietnamese Pitfall Traps:** Hidden camouflaged pitfall traps dot the forest floor. Falling into any trap triggers an instant failure and **restarts Act 1 from the beginning**.

### Act 2 — Exploration & University (`Act2_University.unity`)

1. **Journey to the University:** Using the `Map` and `Compass`, the player navigates through the wilderness to the abandoned University campus.
2. **Restore Facility Power:** Facility doors/systems are offline; player locates the **Generator**, refuels it (`Fuel`), and flips the **Power Switch** to restore emergency lighting and interior access.
3. **Grim Interior Storytelling:** Player explores eerie interior zones—blood trails, shattered containment tanks, and locked prison cells—before reaching the **Communication Control Center**.
4. **Broken Comms & Map Update:** Player inspects the Communication Control Center and discovers the radio rigs are wrecked and missing batteries/components. Analyzing terminal logs updates the `Map` with **crash-site coordinates**.

### Act 3 — Parents, Pilot & Ambush (`Act3_Ambush.unity`)

1. **The Crash Zone:** Player follows the updated `Map` coordinates to the main crash zone, discovering wreckage from the crashed planes and their **parents' bodies**.
2. **Grave Digging Beat:** Player finds a `Shovel` nearby and interacts with the burial site to dig a grave for their parents (emotional narrative sequence driven by `CutsceneSequenceController`).
3. **Surviving Pilot:** While searching the wreckage perimeter, the player discovers a surviving **Lady Captain** NPC.
4. **Nightfall Camp Sequence:** Night falls; the player and Lady Captain make camp and share food. During a quiet moment by the fire, she initiates an intimate moment (unbutton beat — *staged tastefully via camera framing and cutscene hook for expo compliance*).
5. **Sudden Ambush:** Without warning, an arrow strikes the Lady Captain in the eye; she collapses onto the player as **Cannibals** ambush the camp.
6. **Flight & AI Chase Leash:** Unprepared for the pack, the player flees into the dark. The Cannibal AI pursues aggressively, then **breaks off pursuit beyond a set leash distance** (`maxLeashDistance`), resetting back to the camp.
7. **Counterattack & Liberation:** Player recovers and equips the **`Crossbow` + `Machete`**, circles back to the ambush site, and eliminates the cannibals feeding on the pilot.

### Act 4 — Endgame (`Act4_Endgame.unity`)

1. **Weapon Center Armory:** Player reaches the hidden/fortified **Weapon Center**, unlocking:
   - **Firearms** (ranged rifle/sidearm upgrade)
   - **Tactical Suit** (armor mitigation upgrade)
   - **Grenades** (physics throwable with AoE damage + boss stagger)
   - **Working Communication Device**
2. **Push Back to the University:** Armed and armored, the player clears remaining hostile threats along the route back toward the University.
3. **Boss Encounter — Mutilated Bear:** Blocking the final approach is the **Mutilated Bear** boss (high-HP creature mutated/scarred like the University containment experiments). Player defeats it using upgraded firearms and tactical Grenades (which stagger the boss).
4. **Final Transmission & Rescue:** Player installs the working **Communication Device** at the University Comms Center and broadcasts the rescue call to the **Australian Government** → triggers the **Finale Win Screen**.

---

## 3. Items, Gear & Encounters Matrix

| Act | Scene | Key Collectibles & Gear | Hazards & Enemies | Progression Gate |
|---|---|---|---|---|
| **Act 1** | `Act1_Forest.unity` | `Map`, `Compass`, `Instruction Book`, `Painkillers`, `Water Bottle`, `Chocolates`, `Stick`, `Vine`, `Arm Splint`, `Canned Rations`, Raw Meat | Broken arm debuff, Health/Stamina drain, Forest Animal, **Vietnamese Pitfall Traps** (restart Act 1) | Campfire lit in fenced Army Camp |
| **Act 2** | `Act2_University.unity` | `Fuel`, `Power Switch` access, Comms logs | Darkness / locked power gates, environmental horror storytelling | Generator powered + Comms inspected → Map updated |
| **Act 3** | `Act3_Ambush.unity` | `Shovel`, shared camp rations, `Crossbow`, `Machete` | **Cannibal Pack** (Alert → Chase w/ leash → Attack) | Grave dug, Ambush survived, Cannibal pack eliminated |
| **Act 4** | `Act4_Endgame.unity` | **Firearms**, **Tactical Suit**, **Grenades**, **Working Communication Device** | Hostile threats, **Mutilated Bear Boss** | Bear defeated + Rescue Signal transmitted |
