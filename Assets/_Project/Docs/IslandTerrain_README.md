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
  LagoonWater                explicit lagoon surface at (1700, 15.03, 1250), no collider
  SwampWater                 shallow swamp pond plane (no collider)
  RiverWater                 river ribbon mesh (no collider)
  FlowerBushes               sparse URP-safe prefab flower clusters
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
| Size | 2000 x 200 x 2000 m |
| Generated height range | 0-170 m (TerrainData vertical extent is 200 m) |
| Heightmap | 1025 |
| Alphamap | 1024 |
| Detail resolution | 1024 (16 patches) |
| Sea level | 15 m |
| North | +Z |
| Main island | one, irregular radial coastline distorted by seeded noise |

Coast shape: a gentle sand shelf, then a steep submerged drop to 0 m. The north-east
sector is a cliff coast (the beach shelf is almost removed there). An optional
grayscale island-mask PNG (white = land) replaces the procedural coastline.

Heights are generated in metres and normalized by the TerrainData vertical size before
`SetHeights` (for example, 15 m is `0.075` of a 200 m terrain). The default mountain
height is capped at 170 m (`0.85`). Generation logs the final height min/max/mean and
all zone-marker heights in both metres and normalized units.

---

## Parameters

### Output

| Field | Default | Notes |
|---|---|---|
| Scene Path | `Assets/_Project/Scenes/IslandTerrain_Generated.unity` | created/opened, never an existing scene |
| Open Scene When Done | on | |
| Render Map After Generate | on | writes the PNG at the end |
| Add Sun Light | on | skipped if a directional light already exists |
| Generate Water | on | ocean + swamp + river + lagoon |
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
| Detail Density | 1 (per detail cell; 0-6 slider) |
| Jungle / Valley Trees | 1 / 0.25 density multiplier |
| Mountain / Beach Trees | 0.25 / 0.35 density multiplier |
| Jungle / Valley Grass | 1 / 0.35 density multiplier |
| Beach Tufts / Swamp Ferns | 0.08 / 0.65 density multiplier |
| No Grass Above | 138 m |
| Flower Clusters | 500 (up to 3000) |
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
- Detail grass: Toby `GrassMedium_A/B/D`, `GrassShort_A-D`, `GrassBig_A/B` and
  `TerrainDemoScene_URP` `Grass_A-D` (baked to single-mesh prefabs where needed).
- Detail ferns: `TerrainDemoScene_URP` `Fern_A-C`.
- Flower bushes: Toby `FlowersWTTFE-A-F` and `TerrainDemoScene_URP` `Bush_Red`,
  `Heather_A/B` as prefab instances. (`Red_Bush` is not present in the installed pack.)
- Rocks: `Assets/TerrainDemoScene_URP/Prefabs/Rocks/*` plus `RocksTTFEL_A-G`.
- Cliff rocks: `CliffRockTTFEL_A/B`.

Rules:

- Regional density controls are exposed in the window: jungle/valley/mountain/beach
  trees, jungle/valley grass, beach tufts, swamp ferns, grass height limit and flower
  cluster count.
- Dense grass covers JungleFloor and Grass regions, with lighter grass in the valley;
  sparse tufts may appear on dry sand. Grass is excluded from wet sand, paths, pads,
  rock, mud, swamp water, the lagoon and terrain above the grass-height limit.
- Ferns are selected on jungle-floor and swamp-edge cells. Flower clusters use prefab
  instances in the valley, clearings and path verges; they avoid paths, pads, beach,
  swamp, rock, mud and water.
- Trees are dense in jungle lowlands, open/sparse in the valley and camp, sparse
  conifers on mountains, and rare on dry beaches; wet-sand zones have no trees.
- Minimum tree spacing (default 5.5 m); candidates are collected over the whole island
  and shuffled before the budget is applied. The tree target is capped at 60,000.
- The 9 Toby grass + 4 field-grass + 3 fern prototypes use Unity's 16-detail limit.
  Trees are `TreePrototype` instances; grass/ferns are terrain detail layers.
- Every prefab is checked for Built-in `Standard`, `Legacy Shaders` and `Nature`
  materials; those render magenta in URP and are skipped with a warning.
- Toby detail materials are copied into `Assets/_Project/Terrain/Materials/Details/`
  with **GPU instancing disabled**; the pack materials are never edited.
  One `(TTFE) GLOBAL CONTROLLER` is instantiated if Toby assets are used.
- Rocks are prefab instances; a `MeshCollider` is added when the prefab has none.
  Pads and paths stay clear.

---

## Water

- One large ocean plane at sea level (15 m), covering the map and filling the below-sea-level
  lagoon basin and outlet channel.
- A separate 300 x 300 m `LagoonWater` plane at `(1700, 15.03, 1250)` makes the lagoon
  surface explicit in the hierarchy. It uses the same material and has no collider.
- A shallow swamp pond plane and a river ribbon mesh built from the carved river profile.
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
| Maximum Detail Instances | 2,000,000 |
| Draw Instanced | on |

The generation report contains final height min/max/mean, all marker heights, weighted
and dominant alphamap cell counts/percentages, tree count, per-prototype and total detail
counts, flower instances, rock counts and warnings for zero layer coverage or incorrect
terrain size/position/render settings.

---

## Verification checklist (Editor)

1. **Console**: no errors from `LastSignal.IslandTools`. The DBK `CS0619` error is
   pre-existing and unrelated; it only disables `Assembly-CSharp-Editor`.
2. **Menu**: `Tools > Island > Generate Terrain` is present.
3. **Terrain diagnostics**: Console/report heights should range from sea/coast height
   through hills to about 170 m (normalized maximum about 0.85); the mean must be between
   the min and max. Every marker reports a finite height in metres and normalized units.
4. **Layer diagnostics**: confirm all seven layers have nonzero weighted coverage and
   each alphamap cell's weights sum to 1. The report lists weighted and dominant cells.
5. **Scene view**: confirm `IslandTerrain` is at `(0,0,0)`, size is `2000 x 200 x 2000`,
   it is not hidden by Scene Visibility, Draw Heightmap / Draw Instanced / Draw Trees and
   Foliage are enabled, pixel error is 8, and Base Map Distance is at least 1000 m (default 1400).
6. **Pink materials**: check trees, grass, flowers, rocks and cliffs in Scene/Game view.
   The tool skips known Built-in materials; report anything magenta.
7. **Zone heights**: select each marker under `IslandMarkers` and compare Y with the
   zone table. The pads should be flat to within a few centimetres.
8. **Vegetation**: tree count must not exceed 60,000; inspect the 16 detail prototypes,
   totals and named flower instances in the report. Keep paths, pads, wet sand, rock,
   mud and water clear.
9. **Water**: confirm Ocean, SwampWater, RiverWater and LagoonWater exist and have no
   colliders; walking into the sea is blocked by `OceanBoundary`.
10. **Map**: open `Assets/_Project/Textures/IslandMap.png`; north is up.
11. **URP**: SRP Batcher stays enabled (project setting, not changed by the tool); GPU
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
