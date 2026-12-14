# Real asset replacement report

## Findings and decisions

| Object | Source | Size | Decision |
|---|---|---:|---|
| Boar | Extracted `source/BOAR_DEMO.fbx`, imported at `Assets/_Project/Art/Act3/boar-realistic-3d-model-demo-free/model/BOAR_DEMO.fbx` | 11.028 MB | **REAL**. 14,800 source triangles, a 134-node skeleton, and three animation stacks: `Boar_Breathing`, `Boar_Idle`, `Boar_WalkFast_F`. No run or death clip. `WalkFast_F` drives walk and run; death uses a procedural fall. Expected `Boar_M_BC.png` (5.044 MB, 2048x2048) and `T_Lower.png` (1.938 MB, 2048x2048) already exist in the project. |
| Crossbow | `Zyklus18_Zeile8.zip` -> `tripo_convert_be4448f4-0969-48ef-9619-143eb5e9a67a.fbx` | ZIP 60.660 MB; FBX 58.735 MB | **FALLBACK** for crate and held views. The FBX exceeds the 50 MB commit limit, so it was not copied into Assets. The existing primitive crate and held visuals remain. Extracted textures: basecolor 1.151 MB, normal 0.703 MB, metallic 1.875 MB, roughness 1.099 MB, RM 0.628 MB. |
| Bridge | `Assets/_Project/Art/models/bridge/source/Bridge.fbx` | 0.568 MB | **REAL**. 21,158 source triangles total; the mesh named `Bridge` contributes 2,008 triangles (other FBX meshes: `Bucket`, `Water`, `Earth`). Raw source geometry bounds are about 1.99 x 8.60 x 2.19 FBX units. Builder disables the non-bridge meshes, fits the real model to the crossing, and adds a box-only walk deck collider. |

## Extraction and import decisions

- Boar archive was extracted outside Assets to `E:\Last_signal_extract\boar\`; only `BOAR_DEMO.fbx` was copied into the project. Its builder sets Read/Write off, high mesh compression, and animation import on. The existing color and lower textures are used in a URP Lit material.
- Crossbow archive was extracted outside Assets to `E:\Last_signal_extract\crossbow\`. The model remains outside the repository because it exceeds 50 MB. No glTFast dependency is needed; selected models are FBX.
- Bridge importer metadata already disables Read/Write and enables mesh compression. Its textures folder has no files.

## River crossing and builder result

The generated MainTrail from Range Post 2 `(706, 780)` to BearClearing `(930, 1185)` follows the route through `RiverFord_FoodBunker` `(900, 880)`. River anchors approach from `(868, 985)` and turn toward `(975, 905)`; the ford is 20 m wide. The Act 2 builder places the bridge at `(900, sampled deck Y, 880)`, yaw 26 degrees, with a 28 m span and 5.5 m deck width. It samples both banks and sets the deck top 0.1 m above the higher bank. The audit logs actual Unity renderer bounds, bank heights, deck deltas, box collider presence, and capsule overlap at each end and the middle. The Bridge map marker is hidden until Act 2 is complete.

## Files over 50 MB for manual copy

- `E:\Last_signal_extract\crossbow\tripo_convert_be4448f4-0969-48ef-9619-143eb5e9a67a.fbx` (58.735 MB). It is intentionally not imported/committed. To use the real crossbow later, copy it to `Assets/_Project/Art/Act2/crossbow/` on the Unity PC; the builder loads it from there. Its extracted ZIP is 60.660 MB and need not be copied.

## Unity steps

1. Open `Island_Act1.unity` in the Unity Editor and let the imported boar FBX finish importing.
2. Run `LastSignal/Build Act 2 on Island` to rebuild Act 2 and the bridge, then run `LastSignal/Bridge Audit` from the Editor menu. Confirm the bridge exists, reports REAL, and the three capsule checks are clear.
3. Run `LastSignal/Build Act 3 on Island`, then `LastSignal/Act 3 Audit` from the Editor menu. Confirm boar reports REAL and 14,800 triangles. Enter Play Mode and shoot it with bolts: first hit triggers its charge, the third kills it and drops Raw Meat.
4. If the crossbow FBX is copied to the path above, rerun the Act 2 builder to replace both primitive crossbow views. Without the manual copy, the audit/build log reports FALLBACK.

## Unverified

- Unity Editor is not available as a command in this workspace. Actual FBX renderer bounds, imported animation names/controller playback, runtime triangle count, bridge capsule clearances, and map reveal timing need the listed Unity menu runs.
- River-water collider and kill-zone behavior were not changed, but walking across the built bridge must be confirmed in Play Mode.
