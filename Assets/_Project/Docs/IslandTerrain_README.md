# Island Terrain Generator

Procedural island tool for **Last Signal** (Unity 6000.6.11f1, URP 17.6).

It builds a complete 2 km island in a **new scene**: terrain, zones and pads, the main
route and side trails, a river with a ford, a lagoon, cliffs, 7 terrain layers, terrain
trees, detail grass/ferns, rocks, simple water, a containment boundary and a top-down
map PNG.

Everything is deterministic from a single **Seed**. The same seed plus the same
parameters always produces the same island.

---

## Where the tool lives (one deviation from the brief)

The script is at:

```
Assets/_Project/Editor/IslandTools/IslandTerrainGenerator.cs
```

not directly in `Assets/_Project/Editor/`. Files placed in `Assets/_Project/Editor/`
compile into Unity's default `Assembly-CSharp-Editor`, and that assembly is currently
broken by the DBK pack (`Assets/DBK/Editor/DBK_MeshCombine.cs:51` calls the removed
`Object.GetInstanceID()` overload, error `CS0619`). If the generator lived there, the
menu item would never appear.

`Assets/_Project/Editor/IslandTools/` already has its own editor assembly
(`LastSignal.IslandTools.asmdef`), so the generator compiles independently of that
broken assembly. Nothing in DBK (or any other pack) is modified.

Menu:

```
Tools > Island > Generate Terrain
```

---

## Before you run it

- **Exit Play Mode.** The buttons are disabled while Unity is in Play Mode.
- Unity will ask to save the current scene(s). The tool never edits an existing scene:
  it creates/opens the target scene (`Assets/_Project/Scenes/IslandTerrain_Generated.unity`
  by default) and rebuilds only its own root object and its own generated assets.
- Generation is CPU-heavy (roughly 15-40 seconds). A progress bar is shown.

---

## How to run

1. Open **Tools > Island > Generate Terrain**.
2. Set a **Seed** (or press *Random Seed*).
3. Adjust parameters if needed (defaults match the design brief).
4. Press **Generate**.
5. Wait for the progress bar to finish.
6. The scene is saved and opened. Press **Render Map** any time to refresh
   `Assets/_Project/Textures/IslandMap.png`.

Buttons:

| Button | Behaviour |
|---|---|
| **Generate** | Generates using the current seed and parameters. |
| **Regenerate (new seed)** | Picks a new random seed, then generates. |
| **Render Map** | Re-renders the map PNG from the saved TerrainData (works without regenerating). |

Running Generate again deletes and rebuilds the `IslandTerrainGenerated` root and
overwrites the generated files under `Assets/_Project/Terrain/` and
`Assets/_Project/Textures/`. Nothing else in the scene is touched.

---

## What gets created

### Scene hierarchy

```
IslandTerrainGenerated
  IslandTerrain              Terrain + TerrainCollider
  Ocean                      large transparent water plane at sea level (no collider)
  SwampWater                 shallow swamp pond plane (no collider)
  RiverWater                 river ribbon mesh (no collider)
  IslandMarkers              empty zone markers (no geometry, no colliders)
  OceanBoundary              72 invisible box colliders along the waterline
  IslandProps
    Rocks                    scattered rock prefabs (MeshCollider added when missing)
    CliffRocks               large cliff formations
  IslandSun                  directional light, only if the scene had none
  (TTFE) GLOBAL CONTROLLER   one instance, only if Toby assets were used
```

### Assets

| Path | Contents |
|---|---|
| `Assets/_Project/Terrain/IslandTerrainData.asset` | TerrainData (heights, alphamaps, trees, details) |
| `Assets/_Project/Terrain/IslandTerrainLit.mat` | URP `Terrain/Lit` material |
| `Assets/_Project/Terrain/Layers/*.terrainlayer` | 7 TerrainLayer assets |
| `Assets/_Project/Terrain/Materials/IslandWater.mat` | transparent URP water material |
| `Assets/_Project/Terrain/Materials/Details/*.mat` | Toby detail material copies with GPU instancing off |
| `Assets/_Project/Terrain/Details/*_Detail.prefab` | single-mesh detail prefabs baked from Toby LODs |
| `Assets/_Project/Terrain/Meshes/RiverSurface.asset` | river water ribbon mesh |
| `Assets/_Project/Terrain/GENERATION_REPORT.md` | parameters, counts and warnings from the last run |
| `Assets/_Project/Textures/IslandMap.png` | top-down map |
| `Assets/_Project/Textures/Layer_*.png` | flat colour fallbacks, only if a source texture is missing |

All asset packs (`TerrainDemoScene_URP`, `Toby Fredson`, `DBK`, `vrbn_studios`,
`Mountain Terrain rocks and tree`) are used **read-only**. The tool never writes into
them.

---

## Terrain spec

| Property | Value |
|---|---|
| Size | 2000 x 2000 m |
| Height range | 0-200 m |
| Heightmap | 1025 |
| Alphamap | 1024 |
| Detail resolution | 1024 (16 patches) |
| Sea level | 15 m |
| North | +Z |
| Main island | one, irregular radial coastline distorted by seeded noise |

Coast shape: a gentle sand shelf, then a steep submerged drop to 0 m. The north-east
sector is a cliff coast (the beach shelf is almost removed there). An optional
grayscale island-mask PNG (white = land) replaces the procedural coastline.

---

## Parameters

### Output

| Field | Default | Notes |
|---|---|---|
| Scene Path | `Assets/_Project/Scenes/IslandTerrain_Generated.unity` | created/opened, never an existing scene |
| Open Scene When Done | on | |
| Render Map After Generate | on | writes the PNG at the end |
| Add Sun Light | on | skipped if a directional light already exists |
| Generate Water | on | ocean + swamp + river |
| Generate Ocean Boundary | on | invisible box colliders |
| Generate Vegetation | on | terrain trees + detail grass/ferns |
| Generate Rocks / Props | on | rocks, cliff rocks |

### Terrain Shape

| Field | Default |
|---|---|
| Seed | 20261201 |
| Terrain Size | 2000 |
| Terrain Height | 200 |
| Heightmap Res | 1025 (513 / 1025 / 2049) |
| Alphamap Res | 1024 (512 / 1024) |
| Detail Res | 1024 (512 / 1024) |
| Sea Level | 15 |
| Island Radius | 940 |
| Coastline Noise | 70 |
| Beach Shelf Width | 110 |
| Underwater Drop | 14 (steep enough that the player cannot walk out) |
| Broad Hills / Hill Detail / Ridge Detail | 12 / 22 / 34 |
| Mountain Peak | 170 (a local summit cone puts the highest ground at the requested peak) |
| Island Mask PNG | empty (optional grayscale white = land) |

### River, Ford and Lagoon

| Field | Default |
|---|---|
| River Width | 6 m |
| River Depth | 1.4 m |
| Ford Width | 20 m |
| Ford Depth | 0.35 m (shallow, walkable) |
| Lagoon Floor | 7.5 m (below sea level, so the lagoon fills) |

### Paths

| Field | Default |
|---|---|
| Main Trail Width | 5 m |
| University Road Width | 6 m |
| Secondary Trail Width | 4.5 m |
| Trail Max Grade | 30 deg |
| Road Max Grade | 15 deg |

### Vegetation and Rocks

| Field | Default |
|---|---|
| Tree Target | 14000 |
| Tree Min Spacing | 5.5 m |
| Tree Slope Limit | 35 deg |
| Detail Density | 1 (per detail cell) |
| Rock Count | 260 |
| Cliff Rock Count | 44 |

### Map

| Field | Default |
|---|---|
| Map Size | 2048 x 2048 |

---

## Zones

Every zone becomes an empty GameObject under `IslandMarkers`, at the terrain height at
its centre. Pads are flat (exactly one height inside the pad core) and blended into the
surrounding terrain.

| Marker | World (x, z) | Pad | Pad height |
|---|---|---|---|
| `CrashSite` | 400, 350 | circle r 22 m | 27 m |
| `Swamp_GuardPost2` | 650, 620 | circle r 16 m | 24 m |
| `BlockedRoad` | 720, 780 | circle r 9 m | 35 m |
| `BlockedRoadGate` | 738, 796 | marker only | - |
| `RiverFord_FoodBunker` | 900, 880 | circle r 21 m | 35 m |
| `Valley_ArmyCamp` | 1200, 900 | rect 120 x 120 m | 40 m |
| `BearClearing` | 950, 1250 | circle r 30 m | 70 m |
| `UniversityAnchor` | 1000, 1350 | rect 150 x 150 m | 110 m |
| `MountainPeak` | 700, 1500 | marker only | ~170 m |
| `SecondCrashField` | 1650, 1050 | circle r 40 m | 22 m |
| `Lagoon` | 1700, 1250 | basin, no pad | water at 15 m |
| `CannibalCamp_Cave` | 1500, 1500 | circle r 25 m | 65 m |
| `CaveEntrance` | 1566, 1560 | marker only | ~56 m |
| `WeaponCenter` | 1050, 1700 | rect 100 x 100 m | 60 m |

`UniversityAnchor` is deliberately **empty**. No building, geometry or collider is
created for the university.

---

## Paths

- **Main trail** (5 m): crash site -> swamp / guard post 2 -> blocked road -> river ford
  -> valley / army camp -> bear clearing.
- **University road** (6 m): bear clearing -> switchbacks -> university pad. The
  switchbacks keep the road under the 15 degree grade limit.
- **Secondary trails** (4.5 m): valley -> second crash field, valley -> cannibal camp,
  university -> weapon centre.

Each path is grade-limited (30 degrees trails, 15 degrees road), flattened into the
terrain, and painted with the Dirt layer. Pads are never trenched by a path.
`BlockedRoadGate` marks the blocked road start.

---

## Terrain layers

Seven URP layers are created in `Assets/_Project/Terrain/Layers/` and reference the
textures of the (URP-safe) `TerrainDemoScene_URP` layer assets:

| Layer | Source layer |
|---|---|
| Sand | `Black_Sand_A` |
| WetSand | `Pebbles_B` |
| JungleFloor | `Grass_Moss_A` |
| Grass | `Grass_A` |
| Dirt | `Grass_Soil_A` |
| Rock | `Cliff_Mossy_E` |
| Mud | `Tidal_Pools_B` |

Weights come from height, slope, distance to paths, distance to the river, swamp mask
and a moisture noise. If a source texture is missing, a flat colour texture is written
to `Assets/_Project/Textures/` and a warning is added to the generation report.

---

## Vegetation and rocks

Sources (read-only):

- Trees: `Assets/TerrainDemoScene_URP/Prefabs/Trees/*` (Conifer, Cypress, Pine A-D).
- Detail grass: `Toby Fredson` VP_Grass prefabs (baked to single-mesh prefabs).
- Detail ferns/grass: `Assets/TerrainDemoScene_URP/Prefabs/Details/*`.
- Rocks: `Assets/TerrainDemoScene_URP/Prefabs/Rocks/*` plus `RocksTTFEL_A-G`.
- Cliff rocks: `CliffRockTTFEL_A/B`.

Rules:

- Trees are dense in the jungle lowlands, sparse on the beach, valley and clearings.
- No trees or details on paths, pads, the river channel, swamp water, the lagoon or
  slopes above 35 degrees.
- Minimum tree spacing (default 5.5 m); candidates are collected over the whole island
  and shuffled before the budget is applied, so the tree cap never biases one corner.
- Trees are `TreePrototype` terrain instances. Grass/ferns are terrain detail layers.
- Every prefab is checked for Built-in `Standard`, `Legacy Shaders` and `Nature`
  materials; those render magenta in URP and are skipped with a warning.
- Toby detail materials are copied into `Assets/_Project/Terrain/Materials/Details/`
  with **GPU instancing disabled**; the pack materials are never edited.
  One `(TTFE) GLOBAL CONTROLLER` is instantiated if Toby assets are used.
- Rocks are prefab instances; a `MeshCollider` is added when the prefab has none.
  Pads and paths stay clear.

---

## Water

- One large ocean plane at sea level (15 m), covering the whole map. It also fills the
  lagoon and its outlet channel, because that basin is carved below sea level.
- A shallow swamp pond plane and a river ribbon mesh built from the carved river
  profile.
- All water uses one URP Lit transparent material. **No colliders**: the player cannot
  stand on water and cannot swim.

---

## Containment

Two layers of protection:

1. The submerged coast drops at roughly 48-70 degrees, above the CharacterController
   slope limit.
2. `OceanBoundary` is a ring of 72 invisible box colliders at the waterline (solid, no
   renderer), so the player cannot leave the playable island even at the lagoon outlet.

---

## Map

**Render Map** writes `Assets/_Project/Textures/IslandMap.png` at 2048 x 2048
(configurable): height/slope shaded land, blue water, dirt paths, the river, and small
marker icons (white = zones, yellow = blocked road gate, blue = university, orange =
cannibal camp / weapon centre). North is +Z and up.

`Render Map` works without regenerating: it loads the saved TerrainData and renders
from it.

---

## Adding the university later

1. Generate the island (or open the generated scene).
2. Select `IslandMarkers/UniversityAnchor`; it sits at the centre of the flat 150 x 150 m
   pad at ~110 m.
3. Parent the university building prefab under `UniversityAnchor`, or place it with the
   same position/rotation.
4. Keep the building footprint inside the flat pad. The pad core is exactly flat; the
   surrounding 55 m is the blend.
5. If you need a bigger pad or a different height, edit the `UniversityAnchor` entry in
   `BuildLayout()` inside `IslandTerrainGenerator.cs` (the single source of truth) and
   regenerate. The anchor moves with the pad.

Do not run Generate after decorating the scene root: regeneration deletes
`IslandTerrainGenerated`. Anything parented outside that root, or saved as a separate
prefab, is kept.

---

## Performance defaults

| Setting | Value |
|---|---|
| Terrain Pixel Error | 8 |
| Base Map Distance | 1400 m |
| Tree Distance | 600 m |
| Tree Billboard Distance | 200 m |
| Detail Distance | 150 m |
| Detail Density | 0.8 |
| Draw Instanced | on |

The generation report contains the tree instance count, tree/detail prototype counts,
rock counts and the total detail instance count.

---

## Verification checklist (Editor)

1. **Console**: no errors from `LastSignal.IslandTools`. The DBK `CS0619` error is
   pre-existing and unrelated; it only disables `Assembly-CSharp-Editor`.
2. **Menu**: `Tools > Island > Generate Terrain` is present.
3. **Pink materials**: check trees, grass, rocks and cliffs in Scene/Game view. The tool
   skips known Built-in materials; report anything magenta.
4. **Zone heights**: select each marker under `IslandMarkers` and compare Y with the
   zone table. The pads should be flat to within a few centimetres.
5. **Slopes**: the main road should stay under 15 degrees and trails under 30 degrees;
   the coast and north-east cliffs should be steeper than 45 degrees.
6. **Trees**: `Terrain > Paint Trees` or
   `Assets/_Project/Terrain/GENERATION_REPORT.md` for the instance count; trees must be
   absent from pads, paths, the river and swamp water.
7. **Water**: the ocean/river/lagoon have no colliders; walking into the sea is blocked
   by `OceanBoundary`.
8. **Map**: open `Assets/_Project/Textures/IslandMap.png`; north is up.
9. **URP**: SRP Batcher stays enabled (project setting, not changed by the tool); GPU
   instancing is off on the copied Toby detail materials.

---

## Known limitations

- No camera, post-processing or gameplay scripts are created; this is a terrain/scene
  builder only.
- Water does not animate (single flat material, no shader graph or new packages).
- Generated assets are **not committed** by the tool; commit them only when you are
  happy with a seed.
- The terrain layers reference textures inside `TerrainDemoScene_URP`. If that pack is
  removed, reassign the layer textures.
- The island mask PNG must be a normal image file readable by `Texture2D.LoadImage`
  (PNG/JPG). It does not need Read/Write enabled in the importer.
