# Archived island vertical slice builder notes

> **Archived, not current:** this page describes the removed `IslandVerticalSlice.unity` scene and its
> legacy builder. Its build and tree-count menu commands are disabled. The only island scene is
> `Assets/_Project/Scenes/IslandTerrain_Generated.unity`; use `IslandTerrain_README.md` for the
> current generator and the **Tools > Island > Re-apply Grass and Meadow** workflow.

Builder: `Assets/_Project/Editor/IslandTools/IslandSceneBuilder.cs`
Assembly: `LastSignal.IslandTools` (isolated `Editor` asmdef, so it keeps compiling even if a
third-party pack in the project fails to compile).

## Retired menu commands

The former `Build Island Terrain, Vegetation & Zone Markers` and `Report Island Tree Counts`
commands are no longer available. This legacy builder must not be used to create or inspect the
current generated island.

## Historical behavior (not current)

Opening the menu builds the island dressing **into the existing scene**
`Assets/_Project/Scenes/IslandVerticalSlice.unity`.

It is additive and idempotent:

* It re-creates `World/IslandGenerated` (terrain, vegetation, rocks, cliffs) and the
  zone-marker objects it owns, every run.
* It never deletes, renames or re-parents an existing greybox object, never removes a
  component, collider or script, and never edits `Act1_Forest` or `Act2_University`.
* The only side effect on existing content is the extra child objects it adds to the four
  zone GameObjects (`Zone1_CrashSite`, `Zone2_GuardPost`, `Zone3_JungleCamp`,
  `Zone4_UniversityComms`) and the resave of that one scene file.

> It does **not** create a new scene. Terrain, zone markers and the greybox have to live in
> the same scene for the markers to be children of the zones, so `IslandVerticalSlice.unity`
> is the target by design.

## Terrain layers (why only four)

URP's `Universal Render Pipeline/Terrain/Lit` shader renders **four** Terrain Layers in its
forward pass. The builder therefore uses exactly four, all from
`Assets/TerrainDemoScene_URP/Terrain/Layers/`:

| # | Layer | Painted where |
|---|---|---|
| 0 | `Grass_A` | default inland ground |
| 1 | `Grass_Moss_A` | swamp basin at (-70, 20) and damp low ground |
| 2 | `Grass_Soil_A` | 5 m dirt path down the corridor + any slope too steep for grass |
| 3 | `Black_Sand_A` | beach ring (distance > 150 m and height < 1.4 m) |

`Cliff_Mossy_E`, `Pebbles_B`, `Heather_A`, `Black_Sand_Rocks_B` and `Tidal_Pools_B` are shipped
by the pack and can be swapped in if you prefer a mossy cliff look over bare soil on slopes.
Adding a fifth layer needs the `Hidden/Universal Render Pipeline/Terrain/Lit (Add Pass)` shader
and is not done here.

## Heightmap

* 420 m × 420 m, 513 heightmap resolution, terrain positioned at (-210, 0, -165).
* The greybox corridor (x -26..26, z -18..112) is held dead flat at y = 0 so existing props,
  colliders and the NavMesh stay valid.
* Rolling hills and a 16 m ridge east of the corridor; coast falls to a flat beach shelf at
  y ≈ 0.03 outside a 148–196 m radius (no digging below the existing `Ground` plane at y = -0.5,
  so there is no z-fighting).
* A shallow swamp basin at (-70, 20) and a flat 24 m pad at (0, 132) for `UniversityAnchor`.

## Vegetation

| Group | Assets | Technique |
|---|---|---|
| Trees | 6 TerrainDemoScene_URP trees (Conifer, Cypress, Pine_A–D) | **Terrain tree prototypes**, 8 000 instances, budget 60 000 |
| Grass | Toby `GrassMedium_A/B/D`, `GrassShort_A–D`, `GrassBig_A/B`, `Grass_Single_B/C2/E/X` | **Terrain detail prototypes** (13) |
| Ferns | TerrainDemoScene_URP `Fern_A/B/C` | **Terrain detail prototypes** (3) — 16 total, Unity's cap |
| Flowers | Toby `FlowersWTTFE-A…F` | sparse prefab instances (no detail slot left) |
| Shrubs | Toby `ShrubBush_B`, `ShrubBush_C`, `ShrubTree_C`, `ShrubTree(NR)_D` | prefab instances |
| Rocks | TerrainDemoScene_URP `Rock_A_01…Rock_D`, `Rock_Overgrown_A–D` + Toby `RocksTTFEL_A–G` | prefab instances |
| Cliffs | Toby `CliffRockTTFEL_A/B` and their `Grass` variants | prefab instances in a ring at 148–186 m |

**Detail-prefab caveat.** The Toby grass/flower prefabs are LOD hierarchies whose root has no
`MeshFilter`, so the Terrain engine would draw nothing if they were assigned directly. The
builder bakes one flat, single-mesh detail prefab per Toby grass type from its LOD0 mesh and
material into `Assets/_Project/Island/Details/`. LOD groups are otherwise left exactly as
shipped.

Vegetation is kept out of the greybox corridor (12 m verge) and out of the university pad.

## Zone markers

Created as `<Zone>/<MarkerName>` (or `World/ZoneMarkers/<MarkerName>` when there is no natural
zone). Each marker is an empty parent with:

* a child `PLACEHOLDER_<MarkerName>` holding a coloured cube (URP/Lit material, no collider),
* a child `Label` TextMesh showing the marker name.

| Marker | Parent | World position (x, z) |
|---|---|---|
| `CrashPlane_1` | `Zone1_CrashSite` | -13, 8 |
| `GuardPost_1` | `Zone2_GuardPost` | 14.5, 15 |
| `GuardPost_2` | `Zone3_JungleCamp` | 17.5, 63 |
| `GuardPost_3` | `Zone4_UniversityComms` | -19, 92 |
| `FoodBunker_1` | `Zone2_GuardPost` | 13, 40 |
| `FoodBunker_2` | `Zone3_JungleCamp` | -11, 76 |
| `ArmyCamp` | `Zone3_JungleCamp` | -15, 57 |
| `WeaponCenter` | `Zone4_UniversityComms` | 24, 99 |
| `CrashPlane_2` | `World/ZoneMarkers` | 74, 158 |
| `UniversityAnchor` | `World/ZoneMarkers` | 0, 132 — **empty, no building** |
| `OceanBoundary` | `World/ZoneMarkers` | 0, -158 — **empty anchor, no volume or collider** |

There is no zone-list document in the repository, so these positions are a layout decision that
keeps every marker on flat ground along the existing corridor. Move the MarkerSpec entries in
the builder if your zone list differs.

## Still missing

* **Render Map button** — not implemented. It is a UI feature and no spec for it exists in this
  repository or in the task notes available here.
* Nothing else from the stated list is missing: trees, shrubs, grass, flowers, ferns, rocks,
  cliffs, the nine zone markers, the placeholders, `UniversityAnchor` and `OceanBoundary` are all
  built by the menu item.

## Known project blocker (not caused by this builder)

`Assets/DBK/Editor/DBK_MeshCombine.cs(51,35)` fails to compile under Unity 6000.6
(`Object.GetInstanceID()` is now an error-level obsolete API). Because `Assets/DBK` is part of
`Assembly-CSharp-Editor`, that assembly fails, which disables the existing `LastSignal/Build Act 1`
and `Build Act 2` menu items and blocks Play Mode. The island builder is isolated in its own
asmdef, so it is unaffected. Resolution is a separate decision (exclude or remove the DBK pack).

## Current island workflow

Do not run this archived builder. Open `Assets/_Project/Scenes/IslandTerrain_Generated.unity`
and follow the generation or grass-only re-apply instructions in `IslandTerrain_README.md`.

## Historical Editor checks (not applicable to the current scene)

1. **Terrain** — `World/IslandGenerated/IslandTerrain` exists, has `Island_TerrainLit` material and
   paints grass / moss / dirt / sand with no pink.
2. **Trees** — Terrain Inspector → *Paint Trees*: 6 prototypes, ~8 000 instances; `Report Island
   Tree Counts` logs the exact number and it must stay below 60 000.
3. **Details** — *Paint Details*: 16 prototypes (13 grass + 3 ferns).
4. **Corridor** — walk the greybox: no terrain poke-through, no vegetation inside the walls.
5. **Markers** — the nine markers plus `UniversityAnchor` / `OceanBoundary` exist under their
   zones with `PLACEHOLDER_*` cubes and labels.
6. **Pink check** — nothing magenta in the Game view.
7. **Console** — no `[Island] Missing asset` warnings.

### Forest Thickness Presets (150 m Detail Distance)

| Preset | Trees | Scene Understory | Max Painted Details | Est. Visible Details (150 m) | Detail Res |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Low** | 25,000 | 3,000 | 2,500,000 | ~130,000 | 1024 |
| **Medium (Default)** | 45,000 | 6,000 | 4,500,000 | ~220,000 (warn > 250,000) | 1024 |
| **High** | 58,000 | 9,000 | 7,000,000 | ~340,000 | 1024 |

New parameters: `Forest Thickness`, `Tree Limit`, `Detail Distance (m)` (150 m), `Max Plants Per Cell` (8), `Detail Triangle Budget` (4,500,000).
