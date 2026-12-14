# Real asset replacement report

## Findings and decisions

| Object | Source | Size | Decision |
|---|---|---:|---|
| Boar | Extracted `source/BOAR_DEMO.fbx` | 11.028 MB | **REAL**. Copy into `Assets/_Project/Art/Act3/boar-realistic-3d-model-demo-free/model/`. Source FBX has 14,800 triangles, a 134-node skeleton, and three animation stacks: `Boar_Breathing`, `Boar_Idle`, `Boar_WalkFast_F`. It has no run or death clip; use `WalkFast_F` for walk/run and a procedural fall for death. The archive expects `Boar_M_BC.png` and `T_Lower.png`, both already in Assets. |
| Crossbow | `Zyklus18_Zeile8.zip` → `tripo_convert_be4448f4-0969-48ef-9619-143eb5e9a67a.fbx` | ZIP 60.660 MB; FBX 58.735 MB | **FALLBACK**. The FBX exceeds the 50 MB commit limit, so it is not copied into Assets or committed. Extracted source remains at `E:\Last_signal_extract\crossbow\...`; the project’s primitive crate and held crossbow remain in use. Extracted textures: basecolor 1.151 MB, normal 0.703 MB, metallic 1.875 MB, roughness 1.099 MB, and RM 0.628 MB. |
| Bridge | `Assets/_Project/Art/models/bridge/source/Bridge.fbx` | 0.568 MB | **REAL**. The FBX contains 21,158 triangles total; the mesh named `Bridge` contributes 2,008 triangles (the remaining FBX meshes are named `Bucket`, `Water`, and `Earth`). `Bridge` source geometry bounds are about 1.99 × 8.60 × 2.19 FBX units; final Unity renderer bounds depend on import axis/unit transforms and will be logged by Bridge Audit. |

## Extraction and import decisions

- Boar archive: extracted outside Assets to `E:\Last_signal_extract\boar\`. Only `BOAR_DEMO.fbx` is copied into Assets; the two textures are already in the project. FBX import settings use mesh compression, Read/Write disabled, and animation import enabled.
- Crossbow archive: extracted outside Assets to `E:\Last_signal_extract\crossbow\`. The model is too large to commit, so no crossbow model or duplicate texture is copied to Assets. The archive and extracted model are not imported into Unity.
- Bridge FBX import metadata already enables mesh compression and disables Read/Write. There is no bridge texture file in its `textures` folder; the FBX model material import remains enabled.
- No new glTFast dependency is needed; all selected/copied real models are FBX.

## River crossing decision

The generated terrain route from Range Post 2 `(706, 780)` to BearClearing `(930, 1185)` follows `MainTrail` through `RiverFord_FoodBunker` `(900, 880)`. The river course approaches the ford from `(868, 985)` and bends away toward `(975, 905)`; the ford is configured 20 m wide. The route crosses at the ford, so no alternate crossing is needed. Build the bridge under `IslandActs/Act2/Bridge`, centered at `(900, 35.1, 880)` before terrain sampling adjustments, yaw 26 degrees, with a 28 m span (ford width plus 4 m per bank). The builder will sample both bank heights and set the deck 0.1 m above them; Bridge Audit will report the resulting position, renderer size, bank heights, and capsule clearance.

## Files over 50 MB for manual copy

- `E:\Last_signal_extract\crossbow\tripo_convert_be4448f4-0969-48ef-9619-143eb5e9a67a.fbx` — 58.735 MB. Do not add it to this repository. The bridge and boar models are under 50 MB. The original crossbow ZIP is 60.660 MB and is not needed for manual installation once extracted.

## Unverified

- Unity Editor is not available as a command in this workspace. Boar/bridge renderer bounds, actual imported triangle counts, FBX clip import names, bridge collider clearance, the water kill collider behavior, and the menu audit results require the Unity build menus on the Unity PC.
- The bridge model’s Unity renderer bounds may differ from the raw source geometry bounds due to FBX import transforms; the builder measures and logs those bounds after import.

