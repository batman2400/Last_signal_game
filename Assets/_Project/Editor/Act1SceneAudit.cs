using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Act1SceneAudit
{
    [MenuItem("LastSignal/Act 1 Scene Audit")]
    public static void Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[Act1Audit] Exit Play Mode before running audit.");
            return;
        }

        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        var sb = new StringBuilder();
        int floating = 0;
        int sunk = 0;
        int missing = 0;

        sb.AppendLine("[Act1Audit] Scene: " + scene.path);

        // Missing scripts
        var seenMissing = new HashSet<EntityId>();
        for (int i = 0; i < roots.Length; i++)
        {
            foreach (var t in roots[i].GetComponentsInChildren<Transform>(true))
            {
                int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (count <= 0) continue;
                if (!seenMissing.Add(t.gameObject.GetEntityId())) continue;
                missing += count;
                sb.AppendLine("MISSING SCRIPT x" + count + ": " + GetPath(t));
            }
        }

        // Floating / sunk checks
        var terrain = Object.FindAnyObjectByType<Terrain>();
        for (int i = 0; i < roots.Length; i++)
        {
            foreach (var t in roots[i].GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                var go = t.gameObject;
                if (!go.activeInHierarchy) continue;
                if (IsIgnored(go.name)) continue;

                var renderers = go.GetComponentsInChildren<Renderer>();
                if (renderers == null || renderers.Length == 0) continue;
                // Only evaluate top-ish objects to reduce noise: skip children that have renderer-bearing parent.
                if (HasRendererParent(t)) continue;

                Bounds b = renderers[0].bounds;
                for (int r = 1; r < renderers.Length; r++) b.Encapsulate(renderers[r].bounds);
                if (b.size.y > 200f || b.size.x > 500f) continue; // skip huge terrain/water

                float ground = terrain != null ? terrain.SampleHeight(b.center) + terrain.transform.position.y : 0f;
                float bottom = b.min.y;
                float top = b.max.y;
                string path = GetPath(t);
                Vector3 p = t.position;

                if (bottom > ground + 1.5f)
                {
                    floating++;
                    sb.AppendLine($"FLOATING: {path} | pos={p.x:F1},{p.y:F1},{p.z:F1} | bottom={bottom:F2} ground={ground:F2} delta={bottom-ground:F2}");
                }
                else if (top < ground - 0.5f)
                {
                    sunk++;
                    sb.AppendLine($"SUNK: {path} | pos={p.x:F1},{p.y:F1},{p.z:F1} | top={top:F2} ground={ground:F2} delta={ground-top:F2}");
                }
            }
        }

        sb.AppendLine($"[Act1Audit] Summary: FLOATING={floating} SUNK={sunk} MISSING_SCRIPT={missing}");
        Debug.Log(sb.ToString());
        EditorUtility.DisplayDialog("Act 1 Scene Audit", $"FLOATING={floating}\nSUNK={sunk}\nMISSING SCRIPT={missing}\n\nDetails printed to Console.", "OK");
    }

    static bool HasRendererParent(Transform t)
    {
        var p = t.parent;
        while (p != null)
        {
            if (p.GetComponent<Renderer>() != null) return true;
            p = p.parent;
        }
        return false;
    }

    static bool IsIgnored(string name)
    {
        string n = name.ToLowerInvariant();
        return n.Contains("terrain") || n.Contains("water") || n.Contains("ocean") || n.Contains("volume") ||
               n.Contains("camera") || n.Contains("light") || n.Contains("canvas") || n.Contains("eventsystem") ||
               n == "act1systems" || n == "sun" || n == "globalvolume";
    }

    static string GetPath(Transform t)
    {
        var stack = new Stack<string>();
        while (t != null) { stack.Push(t.name); t = t.parent; }
        return string.Join("/", stack);
    }
}
