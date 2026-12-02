# Island terrain generation

Use one island workflow: **Tools > Island > Generate Terrain**, then press **Generate**. The generator builds the terrain and painted layers, river/ford/waterfall/lagoon, boundary, trees, grass and meadow, understory, rocks, flowers, Forest Day lighting, procedural weather sky/clouds, fog, and the global Volume. Separate reapply-grass, river-rebuild, and apply-look menu commands are no longer part of the workflow.

Generation creates or updates the project-owned Clear daytime environment: warm sun with soft shadows, Trilight ambient fill, configurable exponential-squared fog, the weather sky/cloud dome, a skybox reflection source, and the global Volume profile at `Assets/_Project/Settings/IslandForestDayProfile.asset`. It also creates project-owned Toby leaf/billboard material copies and tree-prefab overrides with `Autumn Amount` defaulting to 0. These overrides still reference Toby meshes and textures, so keep that pack available.

The generated water materials use subdued forest-water colours and Fresnel environment reflections. River width, surface offset, deep pool, waterfall drop and lagoon floor remain generator parameters. Grass details and ground textures are generated together; do not run a separate grass refresh after generation.

Generator controls:

- **Sun Elevation**, **Fog**, **Fog Density**, and **Post Exposure** control the generated lighting and atmosphere.
- **Autumn Amount** controls the project-owned foliage material copies.
- **River Surface Width**, **River Surface Offset**, **Deep Pool Depth**, and **Waterfall Drop** control the river features.
- **Pad Falloff** defaults to 1.6. A value of 1.0 reproduces the previous pad-edge falloff; larger values soften future pad transitions without changing their flat cores.
- **Render Map After Generate** can be disabled to skip the optional map image.

## Unity verification checklist

- Run Generate once and confirm generation completes without acceptance errors; do not separately apply grass, lighting, or river rebuild steps.
- Confirm grass/ground layers, sky dome/clouds, light mist, and green foliage appear in Scene/Game view.
- Confirm the river fills its carved bed, reflects the sky, and inspect the ford, waterfall, lagoon, and banks for water overrun.
- Check no materials are pink, the Console is clean, and frame rate is acceptable.
- URP asset and renderer settings are not changed by the generator. Unity is required to verify shader compilation and final rendered appearance; `dotnet` builds do not validate shader variants or rendered visuals.
