# Act Plan

All eight acts share `Island_Act1` under `IslandActs/ActN`. Keep the existing terrain and island markers unchanged. Each act zone uses `ZoneActivator` with 500 m activation / 550 m deactivation and stays `StoryLocked` until the previous act completes.

| Act | Story beats and items | Island marker / objective |
|---|---|---|
| 1 | Crash, land, reach Range Post 1, open crate, take Map and Compass; crate contains Water Bottle, Instruction Book, Chocolates, Bandages, Painkillers, Medkit. The fall sets health and stamina to 50% and points the player at healing items. Read map to begin survival drain. | `CrashSite` (400,350) -> Range Post 1 -> `BlockedRoad` |
| 2 | Road with wrecked tank; Range Post 2 crate gives Crossbow, Crossbow Bolts, and Lighter. | `BlockedRoad` (720,780) -> `RiverFord_FoodBunker` (900,880) |
| 3 | Boar hunt (red beam), then cave (yellow beam), bonfire and cooking. Lighter + Raw Meat makes Cooked Meat. | `BearClearing` (930,1185) -> `CaveEntrance` (1566,1560) |
| 4 | University door is locked; learn it needs power. | `UniversityAnchor` (1000,1350) -> Battery Rawlins |
| 5 | Search Rawlins storage and take the distinct Power Battery. | `Valley_ArmyCamp` pad (1200,900) |
| 6 | At the basketball court cannibals ambush the player. Drop the Power Battery and run; captain is killed in the scripted scene. Return, use stealth/backstabs, crossbow and 10 bolts, clear the cannibals, recover the battery. Use one cannibal model only, capped at 4-6 active enemies. | Court near (1100,1125), flattest ground within 40 m; no terrain edits. Machete is best placed at Range Post 2 so the player can learn stealth before the ambush. `CannibalCamp_Cave` remains unused. |
| 7 | Return to University; deliver Power Battery to PowerBox and open door. Find Radio Battery in comms/server-room locker, send signal, unlock Rawlins weapon storage. | `UniversityAnchor`; then Rawlins at `Valley_ArmyCamp`. Reveal the Rawlins map marker only after Act 4 completes. |
| 8 | Fight the Wendigo alone; rescue arrives after the kill. | Wendigo arena near (1050,1780), existing `SecondCrashField` / nearby terrain marker; no terrain edits. |

## Act 2 placeholders

The Range Post 2 crossbow and lighter are still primitive proxies (the crossbow is a box,
the lighter a small dark box), and the crate/lid use simple box meshes. They **need
unpack/optimise** before shipping. Only the crossbow bolt uses its real FBX
(`Art/Act2/RangePost2/wooden-crate-low-poly-pbr/crossbow-bolt/source/Crossbow Bolt.fbx`).
The bolt's inventory key stays `Crossbow Bolts`; the pickup prompt also shows `Crossbow Bolts`.

The wrecked tank is still the primitive proxy built by `Act2SceneBuilder.CreateTank`. The
`Art/Act2/military-tank` asset is **needs unpack/optimise**: `source/military tank.zip`
contains only `rigging animation.fbx` (6.49 MB, 525 meshes, 167,062 triangles) plus loose
textures that include a 3840×2160 PNG and a 4000×1900 JPEG. It exceeds the ~30k-triangle
and 2K-texture budget, so do not import it automatically; unpack, decimate and convert to
2K textures first.

## Item names and state

Keep inventory names distinct: `Power Battery`, `Radio Battery`, `Lighter`, `Raw Meat`, `Cooked Meat`, `Crossbow`, `Crossbow Bolts`, and `Machete`. `GameStateManager` tracks `powerBatteryLocation` (Rawlins, carried, droppedAtCourt, delivered), captain alive, ambush cleared, door powered, radio battery found, signal sent, and weapon storage unlocked across scene loads. The map shows the player in blue, the next objective in yellow, and only known danger markers in red; the boar is shown with the red danger beam, and the cave switches to the yellow objective beam after the kill. The corner map uses a layered blue player dot so it stays visible over water and parchment.

## Verification checklist

1. Rebuild Act 1 on the island and confirm the crash and Range Post 1 interaction flow, map, and crate contents.
2. Build Act 2 on the island; confirm tank placement, Range Post 2 crate, 3 arrows, crossbow and lighter.
3. Build Act 3; test boar damage/death, Raw Meat, cave entry, lighter use, cooking, and eating.
4. Build Act 4; verify University starts locked and directs the player to Rawlins.
5. Build Act 5; pick up Power Battery and check its saved carried state.
6. Build Act 6; test battery drop/run, captain scene, stealth detection, backstab, crossbow bolts, enemy clear, and battery recovery.
7. Build Act 7; test PowerBox, door, Radio Battery locker, signal, and weapon storage unlock.
8. Build Act 8; confirm one Wendigo boss, solo arena, rescue after victory, and end screen.
9. Run the Act Scene Audit on the open island scene; resolve FLOATING, SUNK, or MISSING SCRIPT findings.

No act scene was built in this cleanup. In Unity, remove the deleted standalone scenes from Build Settings by hand.
