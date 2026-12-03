# Island terrain generation

Use **Tools > Island > Generate Terrain**, then press **Generate**. The generator builds the terrain and painted layers, river/ford/waterfall/lagoon, boundary, trees, ground cover, understory, rocks, flowers, Forest Day lighting, procedural weather sky/clouds, fog, and the global Volume. The ground cover uses the Terrain Demo grass/bush/fern prefabs (Grass_A, Grass_B, Grass_C, Grass_D, GrassDry_A/B/C, Heather_A/B, Fern_A/B/C, Bush_A/B/Twig, Shrub) as a fixed 16-prototype set with instancing enabled on project-owned material copies; nothing in the asset packs is modified.

**Tools > Island > Re-apply Grass and Meadow** changes only the detail prototypes/materials, remapping the existing painted ground-cover counts while preserving occupied terrain cells and leaving heights, terrain layers, trees and water untouched. **Tools > Island > Debug Grass** logs each live prototype's prefab, mesh, material/shader, render mode, instancing flags and non-zero detail-cell count; it reports `[Island] GRASS EMPTY` for a prototype with no occupied cells.

Generation creates or updates the project-owned Clear daytime environment: warm sun with soft shadows, Trilight ambient fill, configurable exponential-squared fog, the weather sky/cloud dome, a skybox reflection source, and the global Volume profile at `Assets/_Project/Settings/IslandForestDayProfile.asset`. It also creates project-owned Toby leaf/billboard material copies and tree-prefab overrides with `Autumn Amount` defaulting to 0. These overrides still reference Toby meshes and textures, so keep that pack available.

The generated water materials use subdued forest-water colours and Fresnel environment reflections. River width, surface offset, deep pool, waterfall drop and lagoon floor remain generator parameters. A full generation paints ground cover with soft, noise-driven light-brown soil patches and retains the existing terrain exclusions.

Generator controls:

- **Ground Cover** exposes per-region grass targets in instances per square metre (meadow, forest floor, forest edge, swamp, beach), a global **Quality Multiplier**, **Detail View Distance (m)**, **Visible Instance Budget** and **Max Painted Instances**.
- **Sun Elevation**, **Fog**, **Fog Density**, and **Post Exposure** control the generated lighting and atmosphere.
- **Autumn Amount** controls the project-owned foliage material copies: 0 is fully green (the default) and 1 reproduces the source Toby Shrub_Leaves dry-leaf blend.
- **River Surface Width**, **River Surface Offset**, **Deep Pool Depth**, and **Waterfall Drop** control the river features.
- **Pad Falloff** defaults to 1.6. A value of 1.0 reproduces the previous pad-edge falloff; larger values soften future pad transitions without changing their flat cores.
- **Render Map After Generate** can be disabled to skip the optional map image.

## Unity verification checklist

- Run Generate once and confirm generation completes without acceptance errors; do not separately apply lighting or river rebuild steps.
- Run **Tools > Island > Debug Grass** and confirm each prototype has non-zero cells, a mesh/material/shader, and instancing enabled.
- Inspect the ground from about 2 m above it: confirm grass is visible, along with ground layers, sky dome/clouds, light mist, and green foliage.
- Confirm the river fills its carved bed, reflects the sky, and inspect the ford, waterfall, lagoon, and banks for water overrun.
- Check no materials are pink, the Console is clean, and frame rate is acceptable.
- URP asset and renderer settings are not changed by the generator. Unity is required to verify shader compilation and final rendered appearance; `dotnet` builds do not validate shader variants or rendered visuals.
