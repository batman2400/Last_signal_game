# Island Terrain Generator

Procedural island tool for **Last Signal** (Unity 6000.6.11f1, URP 17.6).

It builds a complete 2 km island in a **new scene**: terrain, zones and pads, the main
route and side trails, a meandering river with a ford, a lagoon, cliffs, 8 terrain layers,
a mixed forest with saplings and understory, detail grass/ferns, rocks, animated URP water,
a global atmosphere Volume, a containment boundary and a top-down map PNG.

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

## Team setup: asset packs and matching island view

The project repository contains the generator and project-owned code, but **does not contain
redistributable copies of the third-party Asset Store packs**. Teammates must download packs
through their own Unity Asset Store account (with the required team entitlement) and import
them into the exact paths below. Product IDs and versions are taken from the imported Unity
`.meta` files in this checkout; search the Asset Store's **My Assets** by the numeric product
ID if a title is hard to find. Do not download a similarly named replacement: the generator
uses fixed prefab and TerrainLayer paths, and assets/versions can differ visually.

### Packs required for the generated island

| Priority | Asset Store product | Product ID | Version in this project | Import destination | Used by the generator |
|---|---|---:|---|---|---|
| Required | **Unity URP Terrain \| Terrain Sample Project** | `213197` | `1.0.3` | `Assets/TerrainDemoScene_URP/` | Terrain Layers (Grass_A/B, Grass_Moss_A, Grass_Soil_A, Black_Sand_A, Pebbles_B, Cliff_Mossy_E, Tidal_Pools_B); conifer/cypress/pine trees; grass, bush, fern and flower prefabs; rocks; water normal texture. Main source pack for terrain/vegetation. |
| Required | **The Toby Foliage Engine / Light** | `282901` | `2.0.0` | `Assets/Toby Fredson/The Toby Foliage Engine/` (so the top-level folder is `Assets/Toby Fredson/`) | Broadleaf-like ShrubTree_C and ShrubTree(NR)_D; ShrubBush_B/C; grass and flower prefabs; Toby rocks/cliffs; optional `(TTFE) GLOBAL CONTROLLER`. |

Both required packs must be imported before generation. Keep their root names and the internal
folder layout intact; do not rename, move, or re-parent the packs. Some missing paths can be
reported and skipped, producing a different-looking result even if the seed matches.

### Other imported packs used elsewhere in the project

These are present in this checkout but are **not direct inputs to the current island generator**.
Install them if the scene or gameplay feature using them is part of your task; their presence
alone does not alter the generated island forest.

| Asset Store product | Product ID | Version in this project | Import destination | Scope / note |
|---|---:|---|---|---|
| **Mountain Terrain, Rocks and Tree** | `97905` | `3.0` | `Assets/Mountain Terrain rocks and tree/` | Separate mountain/rock/tree demo pack. Not referenced by the island generator's prefab path lists. |
| **vrbn Studios Free Buildings URP Bundle 001** | `264015` | `1.0` | `Assets/vrbn_studios/` | Building content used by other project/demo scenes; not an island generator dependency. |
| **First Person + Third Person \| Character Controllers** | `196526` | `2.0.2` | `Assets/Starter Assets/` | Starter player/controller content for gameplay scenes. Not required to generate terrain. |
| **Destroyed Building Kit - Demo (DBK)** | `174899` | `1.0.1` | Import under `Assets/DBK/` only if a scene needs it | Optional building kit; not used by the island generator. The current pack script has a known Unity 6000.6 editor compile issue at `Editor/DBK_MeshCombine.cs` (`Object.GetInstanceID()` obsolete error); the Island Tools editor assembly is isolated from it. Avoid importing it when working only on the island unless needed. |

A local folder named `Assets/kauai-island-hawaii-pacific-ocean/` also appears in the current
working copy. It contains `source/Kauai Hawaii.zip` and `textures/BING_SAT_WM.png`, but its
Unity metadata has **no Asset Store product ID or version**, and the island generator does
not reference it. Treat it as optional/source material; the team must obtain it from the same
approved source separately if another scene needs it. It is not a reproducible Asset Store
requirement documented by this project.

### Match the generated result on another device

1. Fetch/checkout the team's `islandterrain` branch and open the repository as a Unity project.
2. In Unity Hub, use **Unity 6000.6.11f1** (`ProjectSettings/ProjectVersion.txt`). Let Unity
   finish package resolution. The checked-in manifest uses **Universal RP 17.6.0**; do not
   substitute a different render pipeline or upgrade packs for this comparison.
3. Obtain and import both required packs above in the listed versions and exact destination
   paths. Confirm their folders appear in the Project window before running the generator.
4. Open **Tools > Island > Generate Terrain**. Use Seed `20261201` (the default), leave the
   remaining settings at defaults for the baseline, and press **Generate**. If comparing a
   teammate's non-default result, use their seed *and* their saved generator parameter values;
   a seed alone does not encode every slider.
5. The generator produces the scene at `Assets/_Project/Scenes/IslandTerrain_Generated.unity`
   and its TerrainData, materials, layer assets, report and map under `Assets/_Project/`.
   These are generated outputs and are not included in the repository by this setup guide;
   regenerate them locally with the matching packs. If comparing the optional sky/weather
   view, open the generator's **Weather Preview and Setup** foldout and install the weather
   system into the generated scene, then use its preview controls.
6. Check the Console for missing-prefab warnings, confirm the expected scene/terrain appears,
   then compare Game view with the same quality level and lighting settings. Unity import
   settings, quality tier, hardware and resolution can still make screenshots differ.

Asset Store content is licensed separately and must not be copied into Git or redistributed
with the project. This guide records names, IDs, versions and import paths so each teammate
can obtain the same licensed content through the official account workflow.

---

## Before you run it

- **Exit Play Mode.** The buttons are disabled while Unity is in Play Mode.
- Scene paths are restricted to `Assets/_Project/Scenes/`. The tool creates the target
  scene when it does not exist. If the target already exists, it is rebuilt **only** when
  it carries this tool's ownership marker (`IslandGeneratedSceneMarker`, or the
  `IslandTerrainGenerated` root). Any other scene at that path is refused with a Console
  error, so a hand-made scene can never be overwritten.
- Generation is CPU-heavy (roughly 15-40 seconds). A progress bar is shown.
- Unity prompts to save modified scenes before it switches to the target scene; cancelling
  that prompt aborts the run.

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
`Assets/_Project/Textures/`. Nothing else in the scene is touched. An existing scene at
the target path is only rebuilt when it carries the generator marker; otherwise Generate
stops with a Console error.

---

## Scene cleanup and grass-only re-apply

`Assets/_Project/Scenes/IslandTerrain_Generated.unity` is the only island scene. The old
`IslandVerticalSlice.unity` scene and its exclusive legacy TerrainData, baked detail prefabs,
placeholder materials, and scene-only materials were removed because the current generated
island uses a separate TerrainData and generator output. The legacy `IslandSceneBuilder` code
remains for reference, but its build and tree-count menu commands are disabled so it cannot
recreate or inspect the obsolete scene. Shared materials used by other scenes were retained.

To refresh grass without regenerating the island:

1. Open `IslandTerrain_Generated.unity` and make it the active scene.
2. Choose **Tools > Island > Re-apply Grass and Meadow**.
3. The command checks the scene path, generator marker, Terrain, TerrainData asset, and the
   saved generation report before proceeding. It reuses the report seed and the generator's
   current settings to rebuild only the terrain detail prototypes and detail maps. It does not
   write heights, alphamaps, trees, water, paths, pads, or markers.
4. Before modifying TerrainData it copies the asset to
   `Assets/_Project/Terrain/Backups/IslandTerrainData_<timestamp>.asset`, registers Undo, then
   saves the TerrainData and scene. It enables `drawTreesAndFoliage`, sets detail distance to
   150 m and density to 1, and ignores Quality settings for terrain details.
5. Check the Console for counts per detail prototype and region, the GrassBig/tall meadow and
   valley totals, river-bank and wading-reach grass totals, and the exclusion validation. The
   command reports `[Island] ACCEPTANCE FAIL` if fewer than 100,000 detail instances are
   generated or if any occupied detail cell overlaps a path, pad, river/water exclusion, or
   slope above 35 degrees. All 16 grass/fern detail prototypes are required.

The project currently stores the seed and basic terrain dimensions in its older generation
report. For exact parity after a custom generation, keep the generator's geometry and detail
settings at the values used for that generation; the grass-only command does not regenerate or
infer missing custom parameters from the TerrainData.

In the Editor, confirm the valley still has tall GrassBig meadow, short grass is visible along
the river banks and shallow reaches, paths/pads/water remain clear, and details render out to
150 m with Quality overrides ignored. Unity visual validation is still required.

---

## Exporting external pack dependencies

The generated island and generator-owned assets still reference source assets in the
`TerrainDemoScene_URP` and `Toby Fredson` packs. Do not move either pack based only on a text
search: TerrainData prototype references and nested prefab/material dependencies need Unity's
AssetDatabase to enumerate reliably.

In the Unity Editor, choose **Tools > Island > Export Pack Dependencies**. The command
recursively queries the generated island scene, generator-owned Terrain, Textures, Settings,
Shaders, and weather-material assets, plus every configured pack-source path used by generation.
This includes dependencies reachable from TerrainData prototypes. It writes pack paths, GUIDs,
byte sizes, and totals to `Assets/_Project/Docs/PackDependencies.txt`. Review the exported list
before copying anything.

When migrating, stage the listed files and their `.meta` files outside `Assets` first. Remove or
move the original packs out of `Assets`, then place the files under
`Assets/_Project/Imported/<PackName>/` while preserving each path relative to its pack root and
its original `.meta` GUID. Do not have both copies inside `Assets` at once: duplicate GUIDs can
make Unity resolve references unpredictably. This project has not copied the packs into
`Imported` yet. The copied set is large, so check individual file sizes and shared-storage/Git LFS
policy before committing it.

After migration, reopen the island in Unity and validate imports and references. In particular
check for missing scripts, shader includes, pink materials, Console errors, and GUID collision
warnings.

---

## What gets created

### Scene hierarchy

```
IslandGeneratedSceneMarker   hidden ownership marker (rebuilt-scene guard)
IslandTerrainGenerated
  IslandTerrain              Terrain + TerrainCollider
  Ocean                      large transparent water plane at sea level (no collider)
  LagoonWater                explicit lagoon surface at (1700, 15.03, 1250), no collider
  SwampWater                 shallow swamp pond plane (no collider)
  RiverWater                 river ribbon mesh (no collider)
  ForestUnderstory           shrub, heather and fern prefab instances
  FlowerBushes               sparse URP-safe prefab flower clusters
  IslandGlobalVolume         global post-processing Volume
  IslandWeatherSystem        optional sky dome, moon light, rain and WeatherController
  IslandMarkers              empty zone markers (no geometry, no colliders)
  OceanBoundary              72 invisible box colliders along the waterline
  IslandProps
    Rocks                    scattered rock prefabs (MeshCollider added when missing)
    CliffRocks               large cliff formations
  IslandSun                  directional light assigned to RenderSettings.sun
  (TTFE) GLOBAL CONTROLLER   one instance, only if Toby assets were used
```

### Assets

| Path | Contents |
|---|---|
| `Assets/_Project/Terrain/IslandTerrainData.asset` | TerrainData (heights, alphamaps, trees, details) |
| `Assets/_Project/Terrain/IslandTerrainLit.mat` | URP `Terrain/Lit` material |
| `Assets/_Project/Terrain/Layers/*.terrainlayer` | 8 TerrainLayer assets |
| `Assets/_Project/Settings/IslandForestVolumeProfile.asset` | generated URP Tonemapping, Color Adjustments, Bloom and Vignette profile |
| `Assets/_Project/Scripts/Weather/WeatherController.cs` | optional runtime day/night and weather controller, in `LastSignal.Weather` assembly |
| `Assets/_Project/Shaders/IslandWeatherSky.shader` | project-owned procedural sky and scrolling cloud dome shader |
| `Assets/_Project/Materials/Weather/*.mat` | generated URP sky and rain materials, created when weather is installed |
| `Assets/_Project/Terrain/Materials/IslandWater_*.mat` | four `LastSignal/Island Water` materials: Ocean, River, Lagoon, Swamp |
| `Assets/_Project/Shaders/IslandWater.shader` | project-owned URP water shader (animated normals, depth colour, foam, transparency) |
| `Assets/_Project/Textures/IslandWaterNormal.png` | generated normal-map fallback, only if the pack normal is missing |
| `Assets/_Project/Terrain/Materials/Details/*.mat` | project-owned copies of detail materials with GPU instancing enabled |
| `Assets/_Project/Terrain/Details/*_Detail.prefab` | single-mesh detail prefabs baked from source detail meshes/LODs |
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
| Size | 2000 x 344 x 2000 m (replaces old 200 m) |
| Generated height range | 0-320 m (TerrainData vertical extent is 344 m = mountainHeight + 24 m; replaces old 170 m / 200 m) |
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
| Scene Path | `Assets/_Project/Scenes/IslandTerrain_Generated.unity` | must stay under `Assets/_Project/Scenes/`; existing scenes are rebuilt only if they carry the generator marker |
| Open Scene When Done | on | |
| Render Map After Generate | on | writes the PNG at the end |
| Add Sun Light | on | create IslandSun if needed; an existing directional light is reused and configured |
| Generate Water | on | ocean + swamp + river + lagoon |
| Generate Ocean Boundary | on | invisible box colliders |
| Generate Vegetation | on | terrain trees + detail grass/ferns |
| Generate Rocks / Props | on | rocks, cliff rocks |

### Terrain Shape

| Field | Default |
|---|---|
| Seed | 20261201 |
| Terrain Size | 2000 |
| Terrain Height | 344 (`mountainHeight + 24 m`; replaces old 200 m) |
| Heightmap Res | 1025 (513 / 1025 / 2049) |
| Alphamap Res | 1024 (512 / 1024) |
| Detail Res | 1024 (512 / 1024) |
| Sea Level | 15 |
| Island Radius | 940 |
| Coastline Noise | 70 |
| Beach Shelf Width | 110 |
| Underwater Drop | 14 (steep enough that the player cannot walk out) |
| Broad Hills / Hill Detail / Ridge Detail | 12 / 22 / 34 |
| Mountain Peak | 320 (natural summit or optional Summit Lake; replaces old 170 m) |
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
| Tree Target | 25000 (clamped to 60000) |
| Tree Min Spacing | 5.5 m |
| Tree Slope Limit | 35 deg maximum |
| Sapling Clusters | 1800 (saplings use independent 0.2-0.55 width/height scales) |
| Understory Target | 5000 prefab instances |
| Ground cover | fixed 16-prototype set: short/medium/tall grasses, dry grasses, heather, ferns, bushes; see Ground Cover section |
| Meadow / forest floor / forest edge / swamp / beach grass targets | 6 / 3 / 4.5 / 2 / 0.2 instances per m2 |
| Quality Multiplier, Detail View Distance, Visible Instance Budget, Max Painted Instances | 1 / 220 m / 400,000 / 4,000,000 |
| Tree Prototype Weights | eight exposed sliders; valley/open-edge bias for Toby shrub-trees |
| Sun Elevation / Fog / Fog Density / Post Exposure | 38 deg / off / 0.0008 optional / 0 |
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
| `BearClearing` | 930, 1185 | circle r 24 m (blend 34 m, priority 4) | 70 m |
| `UniversityAnchor` | 1000, 1350 | rect 150 x 150 m (blend 55 m, priority 10) | 110 m |
| `MountainPeak` | 758, 1500 (rim) / 700, 1500 (peak) | marker only | 320 m (replaces old 170 m) |
| `SecondCrashField` | 1650, 1050 | circle r 40 m | 22 m |
| `Lagoon` | 1700, 1250 | basin, no pad | water at 15 m |
| `CannibalCamp_Cave` | 1500, 1500 | circle r 25 m | 65 m |
| `CaveEntrance` | 1566, 1560 | marker only | ~56 m |
| `WeaponCenter` | 1050, 1700 | rect 100 x 100 m | 60 m |

`UniversityAnchor` is deliberately **empty**. No building, geometry or collider is
created for the university.

Pad overlaps are resolved by priority. `UniversityAnchor` (priority 10) owns the overlap
band, while `BearClearing` (priority 4) is pulled to `(930, 1185)` and shrunk so its core
and 34 m blend stay clear of the University's 150 x 150 m core. River and lagoon carving
exclude every pad core, and the lagoon gets an extra 30 m buffer around
`SecondCrashField`, so the ford pad and the second-crash approach are never carved. Pad
cores are re-flattened after the river/lagoon pass and again protected during the final
path grading.

---

## River

The river runs from the mountain spring at `(760, 1452)` through the ford at `(900, 880)`
to the lagoon mouth at `(1700, 1250)`. In addition to the ford, two designated shallow
wading reaches are blended into the upstream and downstream course for optional player
crossings; authored trails still cross only at the ford. Coarse anchors describe the route;
`BuildRiverCourse()` turns them into a dense (~3 m) course:

- The anchors are rounded (`SmoothPointList`) and then offset sideways by a seeded,
  low-frequency meander (roughly 19 m + 8 m upper, 25 m + 10 m lower, plus a small
  5.3-cycle detail). An envelope fades the offset to zero at both ends, so the source,
  ford and lagoon points stay pinned.
- Width is modulated around the 6 m default and clamped to **4-10 m**, so narrow runs
  alternate with wider pools. Depth uses the same low-frequency variation around 1.4 m.
- Two smooth wading reaches blend to a configurable **0.38 m** channel depth (slider range
  0.2-0.55 m). They are broad enough to cross on foot but remain unpaved riverbed; the ford
  remains the only authored trail crossing.
- Within 14-46 m of the ford the course blends to the **20 m wide, 0.35 m deep** gravel
  bar, so the ford is a local widening rather than a separate straight section.

`CarveRiver()` resamples the course at 4 m and stamps it as a channel:

- Water follows the ground, is forced downhill (max 3 cm per step, then 6 mm per step),
  and is smoothed. The final eight samples blend into the lagoon/ocean join; the entire
  surface is kept at least `seaLevel + 0.03 m` and meets the mouth at `seaLevel + 0.05 m`.
  This prevents the ribbon from ending below sea level or being cut short before the mouth.
- The ford pad is **not** carved. Instead the water is raised to a thin sheet about
  2.5 cm over the flat pad and blended back into the upstream/downstream channel over
  8 m, so the crossing stays shallow and walkable.
- The cross-section is deeper in the centre and shallow at the edges (edge depth is 32 %
  of centre depth), with the flat bed occupying the inner 20-95 % of the half-width and a
  smooth 9 m bank blend. The two wading reaches and ford use their configured shallow
  depths. The carve only ever lowers terrain (`target >= existing` is skipped), and every
  pad core is excluded.
- The terrain layers make a green grass/moss band along the banks; patchy gravel, dirt and
  rock are confined to the immediate water edge rather than painting the whole bank bare.

The water ribbon mesh follows the final carved heights from the source all the way to the
lagoon mouth, remains inside the carved bed (92 % of the half-width), clamps itself just
under a higher real bank, and keeps the thin sheet on the flat ford pad. UV.y is distance
along the flow and UV.x is across the width; UV1.x stores local water depth in metres for
the shader fallback.

---

## Paths

- **Main trail** (5 m): crash site -> swamp / guard post 2 -> blocked road -> river ford
  -> valley / army camp, then back through the ford and south to bear clearing.
- **University road** (6 m): bear clearing -> switchbacks -> university pad.
- **Secondary trails** (4.5 m): valley -> second crash field, valley -> cannibal camp,
  university -> weapon centre. The cannibal-camp trail and the main trail return to the
  ford instead of cutting the river further east.

Paths are the **final terrain edit**, applied after pads, river and lagoon:

1. Each route is resampled at 5 m.
2. Samples inside a pad core are pinned to that pad's exact height.
3. The profile is smoothed and clamped to **85 % of the route limit** (25.5 deg for
   trails, 12.75 deg for the road) to leave an as-built margin.
4. The corridor is written, read back, re-smoothed, re-snapped and re-clamped four times,
   so the final sampled surface - not just the design line - is inside the limit.

The authored trails cross the river only at the ford `(900, 880)`. Two additional
shallow reaches (one upstream and one downstream) are available for player wading; routes
are still checked for accidental river-segment intersections outside the 60 m ford radius.
Every corridor is painted with the Dirt layer, and a path never trenches a pad core.
`BlockedRoadGate` marks the blocked road start.

---

## Terrain layers

Eight URP layers are created in `Assets/_Project/Terrain/Layers/` and reference the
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
| Grass_B | `Grass_B` |

Grass_A and Grass_B alternate by seeded low-frequency noise; Grass_Moss_A forms mottled
moss near swamp/river areas; the Grass_Soil_A-backed Dirt layer receives seeded bare-soil
patches and stronger needle litter under dense canopy. Path and camp edges add trampled
earth. Near the river the weight rules also paint a patchy **gravel/rock shelf** just above
the waterline: Dirt and Rock are mixed in only inside a narrow edge band around the carved
channel, gated by two seeded noise masks so the banks do not get a uniform strip. This
uses the same Rock and Dirt layers as cliffs and paths.

Weights come from height, slope, seeded texture/forest noise, distance to paths, distance
to the river, the swamp mask, moisture noise and **coast distance**. Sand and WetSand are only painted inside
the beach band measured from the shoreline (about 55-95 % of the beach shelf for Sand,
and the first 24-30 m inland for WetSand). Low inland basins therefore stay grass or
jungle instead of turning into sand, and underwater cells are Sand, never WetSand.
Generation reports land-only weighted and dominant coverage per layer and the share of
land cells beyond 30 m from the shoreline whose WetSand weight exceeds 0.1 (limit 1 %,
and zero by construction). If a source texture is missing, a flat colour texture is written to
`Assets/_Project/Textures/` and a warning is added to the generation report.

---

## Vegetation and rocks

Sources (read-only):

- Trees: `Assets/TerrainDemoScene_URP/Prefabs/Trees/*` (Conifer, Cypress, Pine A-D),
  plus Toby `ShrubTree_C` and `ShrubTree(NR)_D` as smaller broadleaf-like prototypes.
  The Toby bark and foliage shaders declare the URP render pipeline.
- Understory: Toby `ShrubBush_B/C`, `ShrubTree_C`, `ShrubTree(NR)_D`; URP pack
  `Bush_A/B`, `Bush_Twig`, `BushDry_A/B`, `Heather_A/B` and `Fern_A-C`.
- Detail grass: Toby `GrassMedium_A/B/D`, `GrassShort_A-D`, `GrassBig_A/B`, URP pack
  `Grass_A/B` and `GrassDry_A/B` (baked to single-mesh prefabs where needed).
- Detail ferns: `TerrainDemoScene_URP` `Fern_A-C`.
- Flower bushes: Toby `FlowersWTTFE-A-F` and `TerrainDemoScene_URP` `Bush_Red`,
  `Heather_A/B` as prefab instances. (`Red_Bush` is not present in the installed pack.)
- Rocks: `Assets/TerrainDemoScene_URP/Prefabs/Rocks/*` plus `RocksTTFEL_A-G`.
- Cliff rocks: `CliffRockTTFEL_A/B`.

Rules:

- Eight tree-prototype weight sliders are exposed. ShrubTree_C and ShrubTree(NR)_D are
  biased toward valley, glade and forest-edge locations; the other prototypes mix by the
  configured weights and regional rules.
- Mature trees receive independent width scales of 0.85-1.2 and height scales of
  0.7-1.35, random yaw and subtle per-instance TreeInstance colour. Saplings are placed in
  small clusters around mature trees and forest edges at independent 0.2-0.55 scales.
- Seeded low-frequency forest noise produces dense stands, thin stands and open glades;
  existing gameplay clearings remain open. The default tree target is 25,000, capped at
  60,000, with 5.5 m mature-tree spacing and a maximum 35-degree slope.
- Regional density controls are exposed for trees, ground grass, beach tufts, swamp ferns,
  valley meadow details, jungle floor details and forest-edge details. Understory prefabs are
  biased toward mature-tree canopy and valley edges, sparse in the Army Camp meadow interior,
  and excluded from paths, pads, beaches, rock, water and steep slopes.
- Grass and fern detail density uses seeded clump/bare-gap noise. Dry grass is selected in
  seeded patches; valley meadows strongly favor the Toby `GrassBig_A/B` prototypes, now
  scaled to 1.8-2.7 height, while path verges prefer shorter grass. Generation reports the
  resulting tall-grass instance count. The 16-prototype budget is 7 Toby short/medium grasses
  + 2 tall Toby grasses + 2 green field grasses + 2 dry grasses + 3 ferns. Flowers remain
  clustered prefab instances in the valley, clearings and path verges.
- Ferns are selected on jungle-floor and swamp-edge cells. Flower clusters use prefab
  instances in the valley, clearings and path verges; they avoid paths, pads, beach,
  swamp, rock, mud and water.
- Trees are dense in jungle lowlands, open/sparse in the valley and camp, sparse
  conifers on mountains, and rare on dry beaches; wet-sand zones have no trees.
- Minimum tree spacing (default 5.5 m); candidates are collected over the whole island
  and shuffled before the budget is applied. The tree target is capped at 60,000.
- **Tree grounding root cause/fix**: tree planting already ran after final `SetHeights`,
  but each `TreeInstance.position.y` was hard-coded to `0f`, so every terrain tree was
  placed at terrain base height and appeared buried. The generator now plants trees after
  final heights and sets `position.y` from
  `terrainData.GetInterpolatedHeight(nx, nz) / terrainData.size.y` (with `nx/nz`
  normalised 0..1). World-object placement for markers, flower prefabs, rocks and cliffs
  uses `FinalHeight(wx, wz)`, which samples `terrainData.GetInterpolatedHeight` when
  `TerrainData` exists and falls back to `HeightAt` during height construction. Rocks
  and cliffs keep their intentional embed offsets (`-0.25 * scale` / `-1.2 * scale`).
- The 9 Toby grass + 2 green field-grass + 2 dry-grass + 3 fern prototypes use Unity's
  16-detail limit. Each is baked into a project-owned single-mesh prefab under
  `Assets/_Project/Terrain/Details/`; `DetailPrototype` uses `VertexLit`, mesh mode and
  `useInstancing=true`. Source materials are copied to
  `Assets/_Project/Terrain/Materials/Details/` with GPU instancing enabled; pack materials
  are never edited. Generate logs instances and non-zero cells per prototype, total non-zero
  cells, totals by region, and an acceptance error below 100,000 detail instances. It also
  reports understory and flower prefab counts by species and region.
- Trees are `TreePrototype` instances; grass/ferns are terrain detail layers. No suitable
  fallen-log prefab was found in the audited packs; rocks and cliff rock clusters are
  scattered as prefab instances.
- Every source prefab is checked for Built-in `Standard`, `Legacy Shaders` and `Nature`
  materials; those render magenta in URP and are skipped with a warning.
  One `(TTFE) GLOBAL CONTROLLER` is instantiated if Toby assets are used.
- Rocks are prefab instances; a `MeshCollider` is added when the prefab has none.
  Pads and paths stay clear.

---

## Lighting and atmosphere

The generator configures `IslandSun` as `RenderSettings.sun`, with a warm colour,
soft shadows and an exposed 30-45 degree elevation slider (default 38 degrees). Ambient
fill uses a brighter tropical sky/green tri-light palette. **Fog is off by default**;
the generator exposes a Fog toggle and density slider (default off, density 0.0008 when
enabled). Re-generating applies the toggle value, so the default generated scene has
`RenderSettings.fog = false` and clear long-distance visibility. Existing generated scenes
retain their saved Lighting settings until regenerated or Fog is unticked in the Lighting
window.

A global URP Volume is added to the generated root. Its profile is saved at
`Assets/_Project/Settings/IslandForestVolumeProfile.asset` with ACES Tonemapping, Color
Adjustments (exposure 0, +5 contrast, +10 saturation), subtle Bloom and Vignette. No
files under `Assets/Settings/` are modified. A camera must have **Post Processing** enabled
for the Volume to affect its image.

### URP Editor checks (read-only until you choose to change them)

- Select the active quality level in **Edit > Project Settings > Quality**, then inspect
  the URP asset assigned to that tier. The PC asset currently has **Depth Texture** and
  **Soft Shadows** enabled; the Mobile asset has both disabled.
- To retain ambient occlusion, select `Assets/Settings/PC_Renderer.asset` and ensure its
  **Screen Space Ambient Occlusion** Renderer Feature is enabled (it is currently active).
- In the active URP asset Inspector, leave **Main Light Shadows** and **Soft Shadows**
  enabled. If distant tree shadows are too coarse, raise **Main Light Shadowmap
  Resolution** to High/Very High; verify frame rate before keeping the higher setting.
- The current PC values disagree: **Project Settings > Quality** reports 40 m, while
  `Assets/Settings/PC_RPAsset.asset` reports 90 m. Inspect the active PC quality tier and
  the URP asset assigned to it, then set both Shadow Distance values to the same choice
  in the Inspector. Prefer 90 m on PC if performance is acceptable; keep 40 m if the
  longer range is too costly. Compare tree-shadow reach in Game view to verify which
  setting is effective for the active tier. Do not edit these values in generator code.

## Day/night, sky and weather

The optional system is installed from **Tools > Island > Generate Terrain > Preview** with
**Add Weather System to Generated Scene**. It only adds objects to a valid generated island
scene; it never edits assets under `Assets/Settings/` or asset packs. The generated root gets
`IslandWeatherSystem` with `WeatherController`, a 4 km inside-facing procedural sky dome, a
cool directional moon and a camera-following rain particle emitter. The sky/rain materials
are created in `Assets/_Project/Materials/Weather/` the first time setup runs. The sky uses
`LastSignal/Island Weather Sky`; rain uses URP Particles/Unlit. No packages are added.

In Play Mode the controller advances a 0-24 h clock (default 07:00, 0.02 h/s; pause and
speed are exposed), smoothly transitions weather presets, rotates the existing
`RenderSettings.sun`, creates a moon fill light, and animates the generated ambient/fog and
Volume values. Installing the system in Edit Mode does not enable fog or alter the scene
lighting; in Play Mode the selected weather preset controls fog, independently of the
base generator toggle. The controller clones the Volume profile at runtime and restores the
original sun, ambient, fog, Volume profile, Toby controller heading and rain state when
disabled. It starts in Storm for the opening; choose another state in the Inspector or
generator preview for Clear, Cloudy, Rain or Night. Night forces the sun below the horizon.
Fog density is configurable per preset from 0 to 0.0008; Clear and Cloudy default to no fog,
Storm and Rain use only light haze, and Night defaults to no fog. The editor preview only
changes scene lighting when a preview value is moved; Clear Preview and saving the scene
restore the previous environment. The legacy `DayNightController` defers while this controller
owns the environment.

| Preset | Coverage / density | Cloud speed | Fog density | Ambient multiplier | Exposure offset | Rain | Wind strength |
|---|---:|---:|---:|---:|---:|---:|---:|
| Clear | 0.28 / 0.62 | 0.006 | Off (0) | 1.00x | 0.00 | 0.00 | 0.18 |
| Cloudy | 0.62 / 0.78 | 0.014 | Off (0) | 0.76x | -0.18 | 0.00 | 0.42 |
| Storm | 0.82 / 0.96 | 0.035 | 0.0008 | 0.45x | -0.65 | 1.00 | 0.90 |
| Rain | 0.72 / 0.86 | 0.024 | 0.0006 | 0.62x | -0.38 | 0.68 | 0.65 |
| Night | 0.70 / 0.84 | 0.008 | Off (0) | 0.20x | -1.10 | 0.00 | 0.22 |

Each preset also exposes cloud softness/colour, saturation and contrast offsets, wind speed and
direction. Sunlight follows the daily arc; dusk warms the sky and sun, and clouds darken with
storm/night state. Storm lightning flashes the sun, sky and a public `UnityEvent` (default
random interval 5-18 s, peak intensity 8). The same wind direction drives clouds and rain; the
Toby global controller's public transform heading is set when available, but its private wind
strength/speed fields are not changed. Storm and Rain use bounded preset densities (defaults
0.0008 and 0.0006); those settings are absolute and no longer multiply a scene fog base. The
rain cap is 2,200 particles/s with 3,200 maximum alive.

Performance cost is one full-screen sky dome pass with three small noise octaves, one
non-shadowing moon directional light, and up to 3,200 camera-following rain particles. The
sky and rain do not cast shadows. Actual frame-rate impact, shader compilation, and visual
quality still require Editor/Game view testing; the project does not use volumetric clouds.

---

## Water

Four bodies share the project-owned `LastSignal/Island Water` shader but get their own
material, so each reads as a different water type:

| Body | Material | Character |
|---|---|---|
| `Ocean` | `IslandWater_Ocean.mat` | slow broad waves, turquoise to deep blue, shoreline foam |
| `RiverWater` | `IslandWater_River.mat` | fast downstream flow, turquoise shallow to dark green deep, bank foam |
| `LagoonWater` | `IslandWater_Lagoon.mat` | calm small ripples, translucent lagoon blue-green |
| `SwampWater` | `IslandWater_Swamp.mat` | nearly still, dark olive, almost no foam |

- One large ocean plane at sea level (15 m), covering the map and filling the below-sea-level
  lagoon basin and outlet channel.
- A separate 300 x 300 m `LagoonWater` plane at `(1700, 15.03, 1250)` makes the lagoon
  surface explicit in the hierarchy. It has no collider.
- A shallow swamp pond plane and a river ribbon mesh built from the final carved channel.
- **No colliders**: the player cannot stand on water and cannot swim.

### Water shader controls

`Assets/_Project/Shaders/IslandWater.shader` is an HLSL URP shader (no Shader Graph or new
packages). It exposes:

| Property | Purpose |
|---|---|
| `_ShallowColor`, `_DeepColor` | colour blend by water depth |
| `_DepthDistance` | depth in metres at which the deep colour is reached |
| `_FlowSpeed`, `_FlowDirection` | UV-space scroll speed and direction (`(0,1)` = downstream on the river) |
| `_RippleScale` | wave/normal frequency |
| `_NormalStrength`, `_NormalTiling` | two scrolling normal layers |
| `_WaveHeight` | small vertex displacement |
| `_FoamAmount`, `_FoamColor`, `_ShoreDistance` | depth-based shoreline foam |
| `_BankFoam` | extra UV-edge foam on the river |
| `_Transparency`, `_RefractionStrength` | translucency and optional scene-colour refraction |
| `_SpecularPower`, `_SpecularStrength` | sun glint |

The shader uses `_Time`, `SampleSceneDepth` and `GetNormalizedScreenSpaceUV` when the
active URP asset enables the Depth Texture. Refraction additionally needs the Opaque
Texture. Both are enabled on `PC_RPAsset` (the active PC quality level). The mobile asset
has them disabled, so the shader falls back to the local water depth stored in UV1 and
skips refraction. Water heights step down with the carved bed instead of forming one flat
sheet, and the ribbon stays inside the banks.

Materials are recreated with the shader when Generate runs. If the pack normal map
`Assets/TerrainDemoScene_URP/Prefabs/Water/Textures/Water_Normal.png` is present it is
reused read-only; otherwise `IslandWaterNormal.png` is generated under `_Project`.

---

## Containment and the ocean boundary

Two layers of protection:

1. The submerged coast drops steeply (roughly 48-70 degrees), above the
   CharacterController slope limit.
2. `OceanBoundary` is a ring of 72 invisible box colliders (solid, no renderer) placed on
   the procedural shoreline at **radius + 8 m**. Each wall is 12 m thick and 90 m tall,
   so its inner face sits about 2 m **seaward** of the waterline. The barrier is in the
   water, not on the sand, so the beach stays walkable; the wall's world Y band is about
   -69 m to +21 m (sea level 15 m), covering the shallow shelf and the drop.

The ocean, lagoon, river and swamp water surfaces keep **no colliders**. `CreateWater()`
does not add one and the tool does not modify any existing water collider. At generate
time the tool logs the wall count, shoreline offset, world Y band, local wall radius and
the CrashSite player-start distance, and raises an acceptance error if the boundary would
sit inside the island or too close to the start. Update this section if you change
`islandRadius`, `coastlineNoise`, `beachWidth` or the coastal sectors.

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
| Detail Distance | 220 m |
| Visible Detail Instances | under 400,000 estimated |
| Detail Instance Density | computed from painted instances / land area, capped by the visible budget |
| Maximum Painted Instances | 4,000,000 |
| Draw Instanced | on |

The generation report contains final height min/max/mean, all marker heights, weighted
and dominant land coverage per terrain layer, tree counts by prototype/region/age class,
canopy/meadow/glade shares, understory species counts, detail counts by prototype, flower
and rock counts, exclusion checks and warnings for zero layer coverage or incorrect terrain
size/position/render settings.

---

## Acceptance validation (Console + report)

Every Generate run writes the following acceptance lines to the Console and to
`GENERATION_REPORT.md`. Any failed check logs `[Island] ACCEPTANCE FAIL: ...` with
`Debug.LogError`, and the run ends with
`[Island] One or more terrain acceptance criteria failed.`

- **Route grades** - per route: maximum, mean and number of 5 m samples over the limit.
  Limits: `UniversityRoad` 15 deg; `MainTrail`, `Valley_SecondCrash`,
  `Valley_CannibalCamp` and `University_WeaponShortcut` 30 deg. Required: **0** samples
  over the limit. The road climbs from BearClearing to the University within 15 deg.
- **Pads** - per pad: target height, final centre height, centre error and core
  max-min. Required: core range < 0.5 m and centre error <= 1 m. The 12 gameplay markers
  are also logged with target vs final.
- **River crossings** - per route: intersections with the river outside the ford.
  Required: **0**. With the meandering course the standalone replica reports `0` for
  every route (`MainTrail`, `UniversityRoad`, `Valley_SecondCrash`,
  `Valley_CannibalCamp`, `University_WeaponShortcut`).
- **Water surface** - the river log reports the cross-section count, triangle count and
  final water height range, and the water mesh is rebuilt from the final carved channel.
  Required: the ribbon stays inside the banks and the ford keeps its thin water sheet.
- **Layers** - land-only weighted and dominant percentage per layer, plus the number of
  land cells more than 30 m from the shoreline whose WetSand weight exceeds 0.1 (limit 1 %).
  Also reports the combined bare-soil coverage (Dirt + Mud) over land and fails when it drops
  below the 4 % minimum, keeping the light-brown soil patches in the 6-10 % range.
- **Ocean boundary** - wall count, shoreline offset, world Y band and the CrashSite
  player-start distance.
- **Vegetation** - tree count (limit 60,000), per-prototype/region/age counts, approximate
  tree canopy/meadow/glade land shares, understory and flower counts by species/region,
  detail instances and non-zero cells by prototype, total detail cells and regional totals
  (limit 16 prototypes). Per-region detail instances per square metre are logged (meadow,
  forest floor, forest edge, swamp, beach) with the visible-instance estimate from
  `detailViewDistance` and `visibleDetailBudget`. The meadow (valley) density must stay at or
  above the 3.00 instances/m2 minimum. Tree grounding validates every terrain tree instance from normalized
  `position.y` against `GetInterpolatedHeight`, reports min/max/mean error, and fails if any
  tree is more than 0.5 m above or below ground. The report audits trees, understory, flowers
  and every populated detail cell against path, pad, water and slope exclusions. Actual counts
  and cover percentages depend on the selected
  seed and must be read from `GENERATION_REPORT.md` after the Editor run; they are not
  fabricated here.

The standalone replica in `%TEMP%\opencode\islandcheck` mirrors this pipeline with the
same default seed (20261201). It is a development check only; the in-Editor values are
the source of truth. With the meandering river it reports: route max grades
`MainTrail 25.51`, `UniversityRoad 13.23`, `Valley_SecondCrash 18.25`,
`Valley_CannibalCamp 24.51`, `University_WeaponShortcut 25.51` deg (all under their
limits); every pad flat to 0.00 m range; and every route has 0 river crossings outside
the ford.

---

## Verification checklist (Editor)

The standalone replica has been run; the items below are **Editor-only** and were not
executed in this change.

1. **Console**: no errors from `LastSignal.IslandTools`, and no
   `[Island] ACCEPTANCE FAIL` lines. The DBK `CS0619` error is pre-existing and unrelated;
   it only disables `Assembly-CSharp-Editor`.
2. **Menu**: `Tools > Island > Generate Terrain` is present.
3. **Scene guard**: set Scene Path to a scene under `Assets/_Project/Scenes/` that this
   tool did not create and press Generate. It must refuse with a Console error and leave
   the scene untouched. A second Generate on the generated scene must succeed.
4. **Route grades**: in the Console/report, every route must show 0 samples over its
   limit, with `UniversityRoad` max < 15 deg and every trail max < 30 deg.
5. **Pads**: every pad reports core range < 0.5 m and centre error <= 1 m. Check the
   University core is 150 x 150 m at `(1000, 1350)` and that BearClearing is at
   `(930, 1185)`.
6. **Layer diagnostics**: confirm all eight layers have nonzero weighted coverage and
   each alphamap cell's weights sum to 1. Compare weighted and dominant land coverage.
   Confirm Sand/WetSand appear only near the coast and WetSand beyond 30 m is under 1 %;
   check seeded Grass_A/Grass_B, moss and soil patches visually.
7. **Scene view**: confirm `IslandTerrain` is at `(0,0,0)`, size is `2000 x 200 x 2000`,
   it is not hidden by Scene Visibility, Draw Heightmap / Draw Instanced / Draw Trees and
   Foliage are enabled, pixel error is 8, and Base Map Distance is at least 1000 m (default 1400).
8. **Pink materials**: check trees, grass, flowers, rocks and cliffs in Scene/Game view.
   The tool skips known Built-in materials; report anything magenta.
9. **Zone heights**: select each marker under `IslandMarkers` and compare Y with the
   zone table. The pads should be flat to within a few centimetres.
10. **Vegetation**: check varied tree widths/heights/colours, both broadleaf-like tree
      prototypes, sapling clusters and understory layers; inspect prototype/region/age and
      species counts. In Terrain Inspector > Paint Details, confirm the expected detail
      prototypes are listed (at most 16), then inspect the terrain close-up for dense but
      patchy green/dry grass, clearly tall GrassBig meadow clumps, shorter path-edge grass,
      ferns and flower clusters. Confirm the generation report has a non-zero tall-grass
      count in the valley. Confirm exclusion violations are zero, tree-grounding error is zero
      (or within the reported tolerance), and no trees/details appear on paths, pads, river,
      water or slopes above 35 degrees. Check no vegetation is pink and check frame rate.
11. **Water and boundary**: confirm Ocean, SwampWater, RiverWater and LagoonWater exist
    with **no colliders**; confirm `OceanBoundary` has 72 walls and that walking into the
    sea is blocked while the beach is still walkable.
12. **Water shader**: confirm the four `IslandWater_*` materials use
    `LastSignal/Island Water` (not URP Lit). Play/Scene view should show moving ripples,
    turquoise shallow to dark green deep river water, bank foam along the river, slow
    broad ocean waves, calm lagoon ripples and an almost still dark swamp. Check the river
    is not flat/blue, is continuous from spring to lagoon/ocean, and meets sea level without
    a dry gap. Check both designated 0.38 m wading reaches and the ford are visibly shallow
    enough to wade, and the river banks read green rather than bare dirt/rock. On the PC
    quality level the depth texture gives shoreline foam; on mobile the shader uses the UV1
    depth fallback.
13. **Map**: open `Assets/_Project/Textures/IslandMap.png`; north is up.
14. **URP**: SRP Batcher stays enabled (project setting, not changed by the tool). Inspect
     `Assets/_Project/Terrain/Materials/Details/` and confirm each generated detail material
     has **Enable GPU Instancing** checked. Confirm the active URP camera has **Post
     Processing** enabled so the global Volume is visible.
15. **Weather**: install the optional system from **Weather Preview and Setup** in the
      generator window. Confirm the Lighting window Fog checkbox remains off after generation
      and weather installation. Check the procedural sky and clouds are not pink, then preview
      Clear at noon, dusk, Night and Storm; confirm a clean bright-blue midday sky, visible
      distant trees/mountain and stars/moon at night. In Play Mode, verify no valley mist in
      Clear/Cloudy/Night and that Storm/Rain retain only very light haze while rain still reads.
      Also verify time progression/pause, Volume transitions, rain following the player/camera,
      and lightning flashes plus the `onLightning` event. Compare Game view and Scene view with
      **Always Refresh** enabled, then watch frame rate and inspect the Console. Shader
      compilation and all visual checks remain unverified until run in Unity 6000.6.11f1 URP.

---

## Known limitations

- No camera or gameplay scripts are created; this is a terrain/scene builder. It does
  create a global URP Volume and profile, which require a camera with Post Processing on.
- The water shader was written against URP 17.6. The Console was reported clean and the
  water materials non-pink, but visual verification in a newly generated scene is still
  pending.
- Water animation is a scrolling-normal/vertex-offset approximation, not a simulation:
  no flow map, no planar reflections and no shoreline wetness decals. Refraction and
  depth foam are unavailable when the active URP asset disables the Opaque/Depth textures.
- Weather sky shader compilation, generated scene setup and weather visuals have not been
  verified in Unity; cloud, rain, lightning and frame-rate checks remain Editor tasks.
- Generated assets are **not committed** by the tool; commit them only when you are
  happy with a seed.
- The terrain layers reference textures inside `TerrainDemoScene_URP`. If that pack is
  removed, reassign the layer textures.
- The island mask PNG must be a normal image file readable by `Texture2D.LoadImage`
  (PNG/JPG). It does not need Read/Write enabled in the importer.

### Forest Thickness Presets (150 m Detail Distance)

| Preset | Trees | Scene Understory | Max Painted Details | Est. Visible Details (150 m) | Detail Res |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Low** | 25,000 | 3,000 | 2,500,000 | ~130,000 | 1024 |
| **Medium (Default)** | 45,000 | 6,000 | 4,500,000 | ~220,000 (warn > 250,000) | 1024 |
| **High** | 58,000 | 9,000 | 7,000,000 | ~340,000 | 1024 |

New parameters: `Forest Thickness`, `Tree Limit`, `Detail Distance (m)` (150 m), `Max Plants Per Cell` (8), `Detail Triangle Budget` (4,500,000).
