# Act 4 University asset report

## Build decisions

| Object | Source file | Size | Decision |
|---|---|---:|---|
| Main University building | `Assets/_Project/Prefabs/Act2/University/PF_University.prefab` | 0.223 MB | Use the existing project university prefab. It is under the repository file limit and includes the main building. A primitive building is generated only if the prefab cannot load. |
| Archived PUBG building source | `Assets/_Project/Art/Act4/pubg-building-low-poly-building/source/building.7z` | 97.372 MB | Do not extract or add to this feature. The existing `PF_University` is the approved building fallback and the archive exceeds the 50 MB limit. The source textures remain where they are. |
| Server rack | `Assets/_Project/Art/Act4/open-network-rack.glb` | 1.128 MB | Load as a real GLB through glTFast; otherwise generate a primitive rack. |
| Network switch | `Assets/_Project/Art/Act4/network-switch.glb` | 0.150 MB | Load as a real GLB through glTFast; otherwise generate a primitive switch. |
| Secondary server rack option | `Assets/_Project/Art/Act4/server-rack.glb` | 0.774 MB | Available real model; the builder selects `open-network-rack.glb` and uses this only as an inventory alternative. |
| Secondary server rack option | `Assets/_Project/Art/Act4/rack-server.glb` | 0.086 MB | Available real model; the builder selects `open-network-rack.glb` and uses this only as an inventory alternative. |
| Power cable | `Assets/_Project/Art/models/power-cable/source/PowerCable_LOD.obj` | 1.081 MB | Load as a real OBJ; otherwise use a primitive fallback. Its texture sources are listed in the inventory below. |
| Lab radio | `Assets/_Project/Art/models/military-radio/source/SM_Radio.fbx` | 0.497 MB | Load as a real FBX; otherwise use a primitive fallback. |
| Front door | No door model found in the checked project art folders | — | Primitive door leaf and BoxCollider, with the center of the doorway left clear. |
| Power box | No power box model found in the checked project art folders or external search | — | Primitive power box with BoxCollider and interaction component. |
| Interior lab and courtyard | No matching room/fence asset selected | — | Primitive room floor, ceiling, walls, and courtyard walls with box colliders. |

All model loads in the builder use `AssetDatabase.LoadAssetAtPath` and construct primitive fallbacks when loading returns null. The build log and Act 4 Audit report the real/fallback result for each selected object. The builder removes imported MeshColliders from heavy assets and leaves the room and entry colliders as boxes. It disables lights inside the real university prefab so its interior stays unpowered.

## External read-only search

- `E:\Last_signal_game\Assets\_Project\Art` exists. Matching items found were the Act 4 rack GLBs and PUBG building textures/archive, plus an `Act2\University.meta`; it did not contain a separate university, door, locker, or power-box model.
- `C:\Last_signal_parked\` was not present.
- No files were copied from either external location.

## Files over 50 MB

`Assets/_Project/Art/Act4/pubg-building-low-poly-building/source/building.7z` is 97.372 MB and is already tracked on the base branch. This feature does not add or alter it. The Act 4 island builder uses `PF_University`, so no manual copy is needed for this build. If the archive is later extracted for a different building, keep the archive outside imported Assets and copy only selected model/texture files under 50 MB.

## Unity verification status

The workspace has no Unity Editor command available, so the builder menus and asset import results could not be run here. Open the project in Unity, let Package Manager resolve glTFast, then run `LastSignal/Build Act 1 on Island` (which now chains Act 2, Act 3, and Act 4) or `LastSignal/Build Act 4 on Island` by itself. Run `LastSignal/Act 4 Audit` and check the console output for actual GLB/OBJ/FBX import results, zone state, door clearance, and triangle count.
## Requested folder inventory

Every file found in the four requested project folders is listed below with its size and extension.

### Assets/_Project/Art/Act4

| File | Size (MB) | Extension |
|---|---:|---|
| `Assets/_Project/Art/Act4/ACT4_ASSET_REPORT.md` | 0.004 | .md |
| `Assets/_Project/Art/Act4/ACT4_ASSET_REPORT.md.meta` | 0.000 | .meta |
| `Assets/_Project/Art/Act4/network-switch.glb` | 0.150 | .glb |
| `Assets/_Project/Art/Act4/network-switch.glb.meta` | 0.000 | .meta |
| `Assets/_Project/Art/Act4/open-network-rack.glb` | 1.128 | .glb |
| `Assets/_Project/Art/Act4/open-network-rack.glb.meta` | 0.000 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building.meta` | 0.000 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/source.meta` | 0.000 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/source/building.7z` | 97.372 | .7z |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/source/building.7z.meta` | 0.000 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures.meta` | 0.000 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/broken floor albedo.png` | 1.311 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/broken floor albedo.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/broken floor normal.png` | 3.851 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/broken floor normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/celing albedo.jpeg` | 0.727 | .jpeg |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/celing albedo.jpeg.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/celing normal.jpeg` | 0.291 | .jpeg |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/celing normal.jpeg.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/Concrete albedo.png` | 1.467 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/Concrete albedo.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/Concrete normal.png` | 5.375 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/Concrete normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/floor albedo.png` | 4.803 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/floor albedo.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/floor normal.png` | 1.823 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/floor normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/roof grill albedo.png` | 1.964 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/roof grill albedo.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/roof grill normal.png` | 1.126 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/roof grill normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wall_01 albedo.png` | 5.101 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wall_01 albedo.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wall_01 normal.png` | 2.108 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wall_01 normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wall_02 albedo.png` | 4.949 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wall_02 albedo.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wall_02 normal.png` | 2.001 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wall_02 normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wall_03  albedo.png` | 5.105 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wall_03  albedo.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wall_03 normal.png` | 2.180 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wall_03 normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wallpaper albedo.png` | 1.312 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wallpaper albedo.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wallpaper normal.png` | 1.209 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/wallpaper normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/widows_doors and stairs albedo.png` | 4.783 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/widows_doors and stairs albedo.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/widows_doors and stairs normal.png` | 1.562 | .png |
| `Assets/_Project/Art/Act4/pubg-building-low-poly-building/textures/widows_doors and stairs normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/rack-server.glb` | 0.086 | .glb |
| `Assets/_Project/Art/Act4/rack-server.glb.meta` | 0.000 | .meta |
| `Assets/_Project/Art/Act4/server-rack.glb` | 0.774 | .glb |
| `Assets/_Project/Art/Act4/server-rack.glb.meta` | 0.000 | .meta |
| `Assets/_Project/Art/Act4/WeaponCenter.meta` | 0.000 | .meta |
| `Assets/_Project/Art/Act4/WeaponsDepot.meta` | 0.000 | .meta |
| `Assets/_Project/Art/Act4/wendigo.meta` | 0.000 | .meta |
| `Assets/_Project/Art/Act4/wendigo/source.meta` | 0.000 | .meta |
| `Assets/_Project/Art/Act4/wendigo/source/Wendigo_final.zip` | 1.294 | .zip |
| `Assets/_Project/Art/Act4/wendigo/source/Wendigo_final.zip.meta` | 0.000 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures.meta` | 0.000 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/hairCard.png` | 2.304 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/hairCard.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/internal_ground_ao_texture.jpeg` | 0.017 | .jpeg |
| `Assets/_Project/Art/Act4/wendigo/textures/internal_ground_ao_texture.jpeg.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Axe_AO.png` | 0.930 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Axe_AO.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Axe_BaseColor.png` | 4.407 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Axe_BaseColor.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Axe_Metallic.png` | 0.395 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Axe_Metallic.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Axe_Normal.png` | 4.744 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Axe_Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Axe_Roughness.png` | 1.649 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Axe_Roughness.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Bottom_AO.png` | 1.191 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Bottom_AO.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Bottom_BaseColor.png` | 3.281 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Bottom_BaseColor.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Bottom_Metallic.png` | 0.004 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Bottom_Metallic.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Bottom_Normal.png` | 4.276 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Bottom_Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Bottom_Roughness.png` | 0.865 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Bottom_Roughness.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Head_AO.png` | 1.261 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Head_AO.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Head_BaseColor.png` | 3.107 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Head_BaseColor.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Head_Metallic.png` | 0.676 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Head_Metallic.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Head_Normal.png` | 4.324 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Head_Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Head_Roughness.png` | 0.967 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Head_Roughness.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_SeveredHead_AO.png` | 1.175 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_SeveredHead_AO.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_SeveredHead_BaseColor.png` | 2.613 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_SeveredHead_BaseColor.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_SeveredHead_Metallic.png` | 0.004 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_SeveredHead_Metallic.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_SeveredHead_Normal.png` | 3.483 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_SeveredHead_Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_SeveredHead_Roughness.png` | 0.026 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_SeveredHead_Roughness.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Torso_AO.png` | 1.456 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Torso_AO.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Torso_BaseColor.png` | 4.156 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Torso_BaseColor.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Torso_Metallic.png` | 0.004 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Torso_Metallic.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Torso_Normal.png` | 5.481 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Torso_Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Torso_Roughness.png` | 0.994 | .png |
| `Assets/_Project/Art/Act4/wendigo/textures/Wendigo_Torso_Roughness.png.meta` | 0.003 | .meta |

### Assets/_Project/Prefabs/Act2/University

| File | Size (MB) | Extension |
|---|---:|---|
| `Assets/_Project/Prefabs/Act2/University/.gitkeep` | 0.000 | .gitkeep |
| `Assets/_Project/Prefabs/Act2/University/PF_Cell1.prefab` | 0.034 | .prefab |
| `Assets/_Project/Prefabs/Act2/University/PF_Cell1.prefab.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act2/University/PF_Cell2.prefab` | 0.034 | .prefab |
| `Assets/_Project/Prefabs/Act2/University/PF_Cell2.prefab.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act2/University/PF_Cell3.prefab` | 0.034 | .prefab |
| `Assets/_Project/Prefabs/Act2/University/PF_Cell3.prefab.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act2/University/PF_CommsRoom.prefab` | 0.071 | .prefab |
| `Assets/_Project/Prefabs/Act2/University/PF_CommsRoom.prefab.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act2/University/PF_Lab1.prefab` | 0.046 | .prefab |
| `Assets/_Project/Prefabs/Act2/University/PF_Lab1.prefab.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act2/University/PF_University.prefab` | 0.223 | .prefab |
| `Assets/_Project/Prefabs/Act2/University/PF_University.prefab.meta` | 0.000 | .meta |

### Assets/_Project/Prefabs/Act4

| File | Size (MB) | Extension |
|---|---:|---|
| `Assets/_Project/Prefabs/Act4/BossArena.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act4/BossArena/.gitkeep` | 0.000 | .gitkeep |
| `Assets/_Project/Prefabs/Act4/BossArena/PF_BossArena.prefab` | 0.018 | .prefab |
| `Assets/_Project/Prefabs/Act4/BossArena/PF_BossArena.prefab.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act4/RescueApproach.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act4/RescueApproach/PF_RescueApproach.prefab` | 0.027 | .prefab |
| `Assets/_Project/Prefabs/Act4/RescueApproach/PF_RescueApproach.prefab.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act4/UniversityComms.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act4/UniversityComms/PF_Item_RadioPartsCrate.prefab` | 0.006 | .prefab |
| `Assets/_Project/Prefabs/Act4/UniversityComms/PF_Item_RadioPartsCrate.prefab.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act4/UniversityComms/PF_UniversityComms.prefab` | 0.025 | .prefab |
| `Assets/_Project/Prefabs/Act4/UniversityComms/PF_UniversityComms.prefab.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act4/WeaponCenter.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act4/WeaponCenter/PF_Item_AmmoBox.prefab` | 0.006 | .prefab |
| `Assets/_Project/Prefabs/Act4/WeaponCenter/PF_Item_AmmoBox.prefab.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act4/WeaponCenter/PF_Item_Grenades.prefab` | 0.006 | .prefab |
| `Assets/_Project/Prefabs/Act4/WeaponCenter/PF_Item_Grenades.prefab.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act4/WeaponCenter/PF_Item_Rifle.prefab` | 0.006 | .prefab |
| `Assets/_Project/Prefabs/Act4/WeaponCenter/PF_Item_Rifle.prefab.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act4/WeaponCenter/PF_Item_TacticalSuit.prefab` | 0.006 | .prefab |
| `Assets/_Project/Prefabs/Act4/WeaponCenter/PF_Item_TacticalSuit.prefab.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act4/WeaponCenter/PF_Item_WorkingCommunicationDevice.prefab` | 0.006 | .prefab |
| `Assets/_Project/Prefabs/Act4/WeaponCenter/PF_Item_WorkingCommunicationDevice.prefab.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act4/WeaponCenter/PF_WeaponCenter.prefab` | 0.031 | .prefab |
| `Assets/_Project/Prefabs/Act4/WeaponCenter/PF_WeaponCenter.prefab.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act4/WeaponsDepot.meta` | 0.000 | .meta |
| `Assets/_Project/Prefabs/Act4/WeaponsDepot/.gitkeep` | 0.000 | .gitkeep |

### Assets/_Project/Art/models

| File | Size (MB) | Extension |
|---|---:|---|
| `Assets/_Project/Art/models/bridge.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/bridge/source.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/bridge/source/Bridge.fbx` | 0.568 | .fbx |
| `Assets/_Project/Art/models/bridge/source/Bridge.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/bridge/textures.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/military-radio.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/military-radio/source.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/military-radio/source/SM_Ampfilter.fbx` | 0.772 | .fbx |
| `Assets/_Project/Art/models/military-radio/source/SM_Ampfilter.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/military-radio/source/SM_HandRadio.fbx` | 0.169 | .fbx |
| `Assets/_Project/Art/models/military-radio/source/SM_HandRadio.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/military-radio/source/SM_Headphones.fbx` | 0.290 | .fbx |
| `Assets/_Project/Art/models/military-radio/source/SM_Headphones.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/military-radio/source/SM_HeadphonesHolder.fbx` | 0.030 | .fbx |
| `Assets/_Project/Art/models/military-radio/source/SM_HeadphonesHolder.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/military-radio/source/SM_Radio.fbx` | 0.497 | .fbx |
| `Assets/_Project/Art/models/military-radio/source/SM_Radio.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/military-radio/source/SM_RadioBattery.fbx` | 0.034 | .fbx |
| `Assets/_Project/Art/models/military-radio/source/SM_RadioBattery.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/military-radio/source/SM_Telephone.fbx` | 0.185 | .fbx |
| `Assets/_Project/Art/models/military-radio/source/SM_Telephone.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/military-radio/source/SM_WailkieTalkieHolder.fbx` | 0.052 | .fbx |
| `Assets/_Project/Art/models/military-radio/source/SM_WailkieTalkieHolder.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/military-radio/source/SM_WalkieTalkie_battery.fbx` | 0.025 | .fbx |
| `Assets/_Project/Art/models/military-radio/source/SM_WalkieTalkie_battery.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/military-radio/source/SM_WalkieTalkie_empty.fbx` | 0.291 | .fbx |
| `Assets/_Project/Art/models/military-radio/source/SM_WalkieTalkie_empty.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/military-radio/source/SM_WalkieTalkie_GPS.fbx` | 0.060 | .fbx |
| `Assets/_Project/Art/models/military-radio/source/SM_WalkieTalkie_GPS.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/military-radio/source/SM_WalkieTalkie_LongAntenna.fbx` | 0.085 | .fbx |
| `Assets/_Project/Art/models/military-radio/source/SM_WalkieTalkie_LongAntenna.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/military-radio/source/SM_WalkieTalkie_ShortAntenna.fbx` | 0.038 | .fbx |
| `Assets/_Project/Art/models/military-radio/source/SM_WalkieTalkie_ShortAntenna.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/military-radio/textures.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/pirate-compass.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/pirate-compass/source.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/pirate-compass/source/M_Compass_L.fbx` | 0.096 | .fbx |
| `Assets/_Project/Art/models/pirate-compass/source/M_Compass_L.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/pirate-compass/textures.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/pirate-compass/textures/Compass_Texture_albedo.jpg` | 0.762 | .jpg |
| `Assets/_Project/Art/models/pirate-compass/textures/Compass_Texture_albedo.jpg.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/pirate-compass/textures/Compass_Texture_AO.jpg` | 0.490 | .jpg |
| `Assets/_Project/Art/models/pirate-compass/textures/Compass_Texture_AO.jpg.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/pirate-compass/textures/Compass_Texture_metallic.jpg` | 0.123 | .jpg |
| `Assets/_Project/Art/models/pirate-compass/textures/Compass_Texture_metallic.jpg.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/pirate-compass/textures/Compass_Texture_normal.png` | 4.126 | .png |
| `Assets/_Project/Art/models/pirate-compass/textures/Compass_Texture_normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/pirate-compass/textures/Compass_Texture_roughness.jpg` | 1.015 | .jpg |
| `Assets/_Project/Art/models/pirate-compass/textures/Compass_Texture_roughness.jpg.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/pirates-map.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/pirates-map/source.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/pirates-map/source/Pirates_Map.fbx` | 0.207 | .fbx |
| `Assets/_Project/Art/models/pirates-map/source/Pirates_Map.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/pirates-map/textures.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/pirates-map/textures/Map_Alb.png` | 41.565 | .png |
| `Assets/_Project/Art/models/pirates-map/textures/Map_Alb.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/power-cable.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/power-cable/source.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/power-cable/source/decimate_cable.py` | 0.003 | .py |
| `Assets/_Project/Art/models/power-cable/source/decimate_cable.py.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/power-cable/source/PowerCable_LOD.obj` | 1.081 | .obj |
| `Assets/_Project/Art/models/power-cable/source/PowerCable_LOD.obj.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/power-cable/source/vgyiea1aw.json` | 0.030 | .json |
| `Assets/_Project/Art/models/power-cable/source/vgyiea1aw.json.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/power-cable/textures.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/power-cable/textures/PowerCable_AO.png` | 0.639 | .png |
| `Assets/_Project/Art/models/power-cable/textures/PowerCable_AO.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/power-cable/textures/PowerCable_BaseColor.png` | 1.035 | .png |
| `Assets/_Project/Art/models/power-cable/textures/PowerCable_BaseColor.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/power-cable/textures/PowerCable_MetallicSmooth.png` | 0.578 | .png |
| `Assets/_Project/Art/models/power-cable/textures/PowerCable_MetallicSmooth.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/power-cable/textures/PowerCable_Normal.png` | 1.305 | .png |
| `Assets/_Project/Art/models/power-cable/textures/PowerCable_Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Booth.bin` | 0.090 | .bin |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Booth.bin.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Booth.gltf` | 0.013 | .gltf |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Booth.gltf.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Booth.mtl` | 0.000 | .mtl |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Booth.mtl.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Booth.obj` | 0.293 | .obj |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Booth.obj.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal1-Diff.png` | 5.911 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal1-Diff.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal1-Normal.png` | 5.041 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal1-Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal1-Rough.png` | 3.904 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal1-Rough.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal2-Diff.png` | 6.618 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal2-Diff.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal2-Normal.png` | 5.107 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal2-Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal2-Rough.png` | 3.962 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal2-Rough.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal3-Diff.png` | 3.387 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal3-Diff.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal3-Normal.png` | 3.090 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal3-Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal3-Rough.png` | 2.514 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Metal3-Rough.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Wood-Diff.png` | 7.770 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Wood-Diff.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Wood-Normal.png` | 5.760 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Wood-Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Wood-Rough.png` | 3.722 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/source/Booth_Extracted/Wood-Rough.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal1-Diff.png` | 4.242 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal1-Diff.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal1-Normal.png` | 4.125 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal1-Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal1-Rough@channels=G.png` | 2.199 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal1-Rough@channels=G.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal2-Diff.png` | 5.157 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal2-Diff.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal2-Normal.png` | 4.190 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal2-Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal2-Rough@channels=B.png` | 0.003 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal2-Rough@channels=B.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal2-Rough@channels=G.png` | 1.751 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal2-Rough@channels=G.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal3-Diff.png` | 2.359 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal3-Diff.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal3-Normal.png` | 2.394 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal3-Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal3-Rough@channels=B.png` | 0.003 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal3-Rough@channels=B.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal3-Rough@channels=G.png` | 0.916 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Metal3-Rough@channels=G.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Wood-Diff.png` | 6.797 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Wood-Diff.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Wood-Normal.png` | 4.969 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Wood-Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Wood-Rough@channels=G.png` | 2.084 | .png |
| `Assets/_Project/Art/models/securityparking-booth-game-asset/textures/Wood-Rough@channels=G.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/Crate.fbx` | 0.039 | .fbx |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/Crate.fbx.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/Crate.mtl` | 0.000 | .mtl |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/Crate.mtl.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/Crate.obj` | 0.017 | .obj |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/Crate.obj.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/textures.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/textures/Crate_Albedo.png` | 1.142 | .png |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/textures/Crate_Albedo.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/textures/Crate_AO.png` | 0.067 | .png |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/textures/Crate_AO.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/textures/Crate_Metalness.png` | 0.004 | .png |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/textures/Crate_Metalness.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/textures/Crate_Normal.png` | 1.458 | .png |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/textures/Crate_Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/textures/Crate_Roughness.png` | 0.141 | .png |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/textures/Crate_Roughness.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/textures.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/textures/Crate_Albedo.png` | 1.140 | .png |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/textures/Crate_Albedo.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/textures/Crate_AO.png` | 0.060 | .png |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/textures/Crate_AO.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/textures/Crate_Metalness.png` | 0.002 | .png |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/textures/Crate_Metalness.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/textures/Crate_Normal.png` | 1.457 | .png |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/textures/Crate_Normal.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/textures/Crate_Roughness.png` | 0.139 | .png |
| `Assets/_Project/Art/models/wooden-crate-low-poly-pbr/textures/Crate_Roughness.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/worn-bandages.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/worn-bandages/source.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/worn-bandages/source/Sketchfab_2023_02_18_04_44_45.blend` | 45.474 | .blend |
| `Assets/_Project/Art/models/worn-bandages/source/Sketchfab_2023_02_18_04_44_45.blend.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/worn-bandages/textures.meta` | 0.000 | .meta |
| `Assets/_Project/Art/models/worn-bandages/textures/SM_bandages_T_bandages_bloody_BaseColor_1001.png` | 14.029 | .png |
| `Assets/_Project/Art/models/worn-bandages/textures/SM_bandages_T_bandages_bloody_BaseColor_1001.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/worn-bandages/textures/SM_bandages_T_bandages_bloody_Metallic_1001-SM_bandages_T_ba.png` | 0.002 | .png |
| `Assets/_Project/Art/models/worn-bandages/textures/SM_bandages_T_bandages_bloody_Metallic_1001-SM_bandages_T_ba.png.meta` | 0.003 | .meta |
| `Assets/_Project/Art/models/worn-bandages/textures/SM_bandages_T_bandages_bloody_Normal_1001.png` | 23.139 | .png |
| `Assets/_Project/Art/models/worn-bandages/textures/SM_bandages_T_bandages_bloody_Normal_1001.png.meta` | 0.003 | .meta |
