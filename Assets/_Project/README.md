# Island Forest Day look

The generated island's environment can be adjusted without regenerating the terrain:

1. Open `Assets/_Project/Scenes/IslandTerrain_Generated.unity` in Unity.
2. Select **Tools > Island > Apply Look (Forest Day)**.
3. Review the Console values and save if Unity prompts.

The command is guarded: it only runs on the generated island scene with its generator marker and the expected `IslandTerrainData.asset`. It sets the warm 38-degree sun, soft shadows, Trilight ambient fill, exponential-squared mist, procedural weather sky/cloud dome, skybox reflection source and a project-owned global Volume profile at `Assets/_Project/Settings/IslandForestDayProfile.asset`. The Clear weather preset remains lightly misted at runtime; Cloudy uses a denser haze.

The command does not regenerate heights, terrain layers, tree/detail positions, or water geometry. It creates project-owned Toby leaf/billboard material copies and tree-prefab overrides, then swaps only matching tree prototype prefabs in the existing TerrainData. `Autumn Amount` defaults to 0; higher values restore the source dry-leaf contribution. The generated overrides still reference Toby meshes and textures, so keep that pack available.

It also updates the four existing island water materials to subdued forest-water colours and Fresnel environment reflections. The reflection shader samples URP's skybox/probe environment; `Apply Look` assigns the procedural sky material as the scene skybox and refreshes the environment.

**Tools > Island > Rebuild River Water** reconstructs the river surface from the seed in `GENERATION_REPORT.md` and replaces only the `RiverWater` mesh/material. It does not write TerrainData heights, layers, trees, details, or the other water objects. It refuses to run outside the guarded generated scene.

Generator controls:

- **Sun Elevation**, **Fog Density**, and **Post Exposure** control the next generated scene and the Forest Day look.
- **Autumn Amount** controls the project-owned foliage material copies.
- **River Surface Width** (default 1.0) fills the carved channel; **River Surface Offset** (default 0.08 m) lifts the surface above the floor.
- **Pad Falloff** defaults to 1.6. A value of 1.0 reproduces the previous pad-edge falloff; larger values soften future pad transitions without changing their flat cores. Existing terrain is not reshaped by Apply Look.

## Unity verification checklist

- Confirm the sky dome/clouds and sun disc appear in Scene/Game view, the mist stays light at island scale, and tree foliage is green with Autumn Amount 0.
- Confirm the river fills its carved bed, has no cyan/white outline, and reflects the sky; inspect the ford and banks for water overrun.
- Check grass/terrain appearance is unchanged by Apply Look, no materials are pink, the Console is clean, and frame rate is acceptable.
- The current PC URP asset has Depth Texture, Opaque Texture, HDR and soft shadows enabled, active SSAO, and a 90 m shadow distance. Renderer/URP assets were not changed.
- Unity is required to verify shader compilation and final rendered appearance; the available `dotnet` builds do not validate shader variants or scene rendering.
