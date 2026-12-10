#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Places organiser-pack prefabs into Act 1 / 2 / 4 scenes under a single OrganiserPack root.
/// Menu: Tools > Organiser Pack > Place In Scenes / Remove From Scenes.
/// Does not edit team gameplay scripts or hand-edit scene YAML.
/// </summary>
public static class OrganiserPackPlacer
{
    const string PrefabDir = "Assets/_Project/Prefabs/OrganiserPack";

    static readonly string[] LegacyTrapNames = { "TrapPit1", "TrapPit2", "TrapPit3" };

    sealed class Placement
    {
        public string prefabName;
        public Vector3 position;
        public Vector3 rotationEuler;
        public string instanceName;
        public bool speedTrapNonLethal;
        public bool disableRadioCollider;
    }

    sealed class ScenePlan
    {
        public string scenePath;
        public string worldRootName;
        public Placement[] placements;
        public bool disableLegacyTraps;
    }

    static ScenePlan[] Plans => new[]
    {
        new ScenePlan
        {
            scenePath = "Assets/_Project/Scenes/Island_Act1.unity",
            worldRootName = "Act1_Island",
            disableLegacyTraps = true,
            placements = new[]
            {
                // Westernmost pit first on the ford→camp trail; tutorial (non-lethal while sprinting).
                new Placement
                {
                    prefabName = "PF_SpeedTrapPit",
                    instanceName = "TrapPit3",
                    position = new Vector3(1034f, 46.429f, 895f),
                    rotationEuler = Vector3.zero,
                    speedTrapNonLethal = true
                },
                new Placement
                {
                    prefabName = "PF_SpeedTrapPit",
                    instanceName = "TrapPit1",
                    position = new Vector3(1040f, 45.819f, 890f),
                    rotationEuler = Vector3.zero
                },
                new Placement
                {
                    prefabName = "PF_SpeedTrapPit",
                    instanceName = "TrapPit2",
                    position = new Vector3(1047f, 45.733f, 894f),
                    rotationEuler = Vector3.zero
                },
                // South bank at the ford; deck above gravel, clear of the wade line.
                new Placement
                {
                    prefabName = "PF_Bridge",
                    instanceName = "PF_Bridge",
                    position = new Vector3(894.7f, 35.15f, 869.2f),
                    rotationEuler = new Vector3(0f, 26f, 0f)
                }
            }
        },
        new ScenePlan
        {
            scenePath = "Assets/_Project/Scenes/Act2_University.unity",
            worldRootName = "Act2_University",
            disableLegacyTraps = false,
            placements = new[]
            {
                new Placement
                {
                    prefabName = "PF_MilitaryRadio",
                    instanceName = "PF_MilitaryRadio",
                    position = new Vector3(-1.15f, 1f, 104.7f),
                    rotationEuler = new Vector3(0f, 180f, 0f),
                    disableRadioCollider = true
                },
                new Placement
                {
                    prefabName = "PF_PowerCable",
                    instanceName = "PF_PowerCable",
                    position = new Vector3(13.15f, 0f, 24.55f),
                    rotationEuler = Vector3.zero
                }
            }
        },
        new ScenePlan
        {
            scenePath = "Assets/_Project/Scenes/Act4_Endgame.unity",
            worldRootName = "Act4_Endgame",
            disableLegacyTraps = false,
            placements = new[]
            {
                new Placement
                {
                    prefabName = "PF_WoodenCrate",
                    instanceName = "PF_WoodenCrate",
                    position = new Vector3(60.95f, 0f, -2.15f),
                    rotationEuler = new Vector3(0f, 20f, 0f)
                }
            }
        }
    };

    [MenuItem("Tools/Organiser Pack/Place In Scenes")]
    public static void PlaceInScenes()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[OrganiserPack] Exit Play Mode before placing.");
            return;
        }

        var log = new StringBuilder();
        var previous = EditorSceneManager.GetActiveScene();

        try
        {
            foreach (var plan in Plans)
                PlaceInScene(plan, log);

            Debug.Log("[OrganiserPack] Place complete.\n" + log);
        }
        finally
        {
            RestoreScene(previous);
        }
    }

    [MenuItem("Tools/Organiser Pack/Remove From Scenes")]
    public static void RemoveFromScenes()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[OrganiserPack] Exit Play Mode before removing.");
            return;
        }

        var log = new StringBuilder();
        var previous = EditorSceneManager.GetActiveScene();

        try
        {
            foreach (var plan in Plans)
                RemoveFromScene(plan, log);

            Debug.Log("[OrganiserPack] Remove complete.\n" + log);
        }
        finally
        {
            RestoreScene(previous);
        }
    }

    static void PlaceInScene(ScenePlan plan, StringBuilder log)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(plan.scenePath) == null)
        {
            log.AppendLine("SKIP missing scene " + plan.scenePath);
            return;
        }

        // Open the target scene alone so saves are clean and prefab links stay valid.
        var scene = EditorSceneManager.OpenScene(plan.scenePath, OpenSceneMode.Single);

        Transform worldRoot = FindRootTransform(scene, plan.worldRootName);
        if (worldRoot == null)
        {
            log.AppendLine("ERROR " + plan.scenePath + ": no root " + plan.worldRootName);
            return;
        }

        // Rerun-safe: drop the previous pack so we never duplicate props.
        DestroyOrganiserPackRoots(scene, log);

        var pack = new GameObject("OrganiserPack");
        pack.transform.SetParent(worldRoot, false);

        // Old pits still run VietnameseTrap (instant reload). Hide them before we spawn speed-trap copies.
        if (plan.disableLegacyTraps)
            SetLegacyTrapsActive(scene, active: false, log);

        foreach (var row in plan.placements)
            PlaceOne(scene, pack.transform, row, log);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("SAVED " + plan.scenePath);
    }

    static void RemoveFromScene(ScenePlan plan, StringBuilder log)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(plan.scenePath) == null)
        {
            log.AppendLine("SKIP missing scene " + plan.scenePath);
            return;
        }

        var scene = EditorSceneManager.OpenScene(plan.scenePath, OpenSceneMode.Single);

        DestroyOrganiserPackRoots(scene, log);

        if (plan.disableLegacyTraps)
            SetLegacyTrapsActive(scene, active: true, log);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("SAVED " + plan.scenePath);
    }

    static void PlaceOne(Scene scene, Transform parent, Placement row, StringBuilder log)
    {
        string prefabPath = PrefabDir + "/" + row.prefabName + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            log.AppendLine("ERROR missing prefab " + prefabPath);
            return;
        }

        // Keeps the prefab connection (important for the 15 MB Island_Act1 scene).
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = string.IsNullOrEmpty(row.instanceName) ? row.prefabName : row.instanceName;
        instance.transform.position = row.position;
        instance.transform.rotation = Quaternion.Euler(row.rotationEuler);

        if (row.speedTrapNonLethal)
        {
            var trap = instance.GetComponent<SpeedTrap>();
            if (trap != null)
            {
                var so = new SerializedObject(trap);
                so.FindProperty("alwaysNonLethal").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else
                log.AppendLine("WARN " + instance.name + " has no SpeedTrap for alwaysNonLethal");
        }

        // Desk interaction must keep hitting CommsControlTerminal on CommsRoom, not this prop mesh.
        if (row.disableRadioCollider)
        {
            var box = instance.GetComponent<BoxCollider>();
            if (box != null)
                box.enabled = false;
            else
                log.AppendLine("WARN " + instance.name + " has no BoxCollider to disable");
        }

        log.AppendLine(FormatLogLine(scene.path, instance.name, instance.transform));
    }

    static void DestroyOrganiserPackRoots(Scene scene, StringBuilder log)
    {
        var found = new List<GameObject>();
        foreach (var root in scene.GetRootGameObjects())
            CollectByName(root.transform, "OrganiserPack", found);

        foreach (var go in found)
        {
            log.AppendLine("REMOVE OrganiserPack in " + scene.path);
            Object.DestroyImmediate(go);
        }
    }

    static void SetLegacyTrapsActive(Scene scene, bool active, StringBuilder log)
    {
        foreach (var trapName in LegacyTrapNames)
        {
            var go = FindByName(scene, trapName);
            if (go == null)
            {
                log.AppendLine("WARN legacy " + trapName + " not found in " + scene.path);
                continue;
            }

            if (go.transform.IsChildOf(FindOrganiserPack(scene)))
            {
                log.AppendLine("WARN skipped " + trapName + " under OrganiserPack");
                continue;
            }

            go.SetActive(active);
            log.AppendLine((active ? "ENABLE" : "DISABLE") + " legacy " + trapName);
        }
    }

    static Transform FindOrganiserPack(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var t = FindTransformByName(root.transform, "OrganiserPack");
            if (t != null)
                return t;
        }
        return null;
    }

    static Transform FindRootTransform(Scene scene, string rootName)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == rootName)
                return root.transform;
        }
        return null;
    }

    static GameObject FindByName(Scene scene, string objectName)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var t = FindTransformByName(root.transform, objectName);
            if (t != null)
                return t.gameObject;
        }
        return null;
    }

    static Transform FindTransformByName(Transform root, string objectName)
    {
        if (root.name == objectName)
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var hit = FindTransformByName(root.GetChild(i), objectName);
            if (hit != null)
                return hit;
        }
        return null;
    }

    static void CollectByName(Transform root, string objectName, List<GameObject> results)
    {
        if (root.name == objectName)
            results.Add(root.gameObject);
        for (int i = 0; i < root.childCount; i++)
            CollectByName(root.GetChild(i), objectName, results);
    }

    static string FormatLogLine(string scenePath, string objectName, Transform t)
    {
        var p = t.position;
        var r = t.rotation.eulerAngles;
        return scenePath + " | " + objectName + " | pos (" +
               p.x.ToString("F3") + ", " + p.y.ToString("F3") + ", " + p.z.ToString("F3") + ") | rot (" +
               r.x.ToString("F1") + ", " + r.y.ToString("F1") + ", " + r.z.ToString("F1") + ")";
    }

    static void RestoreScene(Scene previous)
    {
        if (!previous.IsValid() || string.IsNullOrEmpty(previous.path))
            return;
        if (EditorSceneManager.GetActiveScene().path == previous.path)
            return;
        EditorSceneManager.OpenScene(previous.path, OpenSceneMode.Single);
    }
}
#endif