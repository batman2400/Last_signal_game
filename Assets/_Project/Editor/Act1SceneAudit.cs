using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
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
        int act2Floating = 0;
        int act2Sunk = 0;
        int act2Missing = 0;
        int act2NoCollider = 0;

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
                if (IsAct2Path(t)) act2Missing += count;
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
                    if (IsAct2Path(t)) act2Floating++;
                    sb.AppendLine($"FLOATING: {path} | pos={p.x:F1},{p.y:F1},{p.z:F1} | bottom={bottom:F2} ground={ground:F2} delta={bottom-ground:F2}");
                }
                else if (top < ground - 0.5f)
                {
                    sunk++;
                    if (IsAct2Path(t)) act2Sunk++;
                    sb.AppendLine($"SUNK: {path} | pos={p.x:F1},{p.y:F1},{p.z:F1} | top={top:F2} ground={ground:F2} delta={ground-top:F2}");
                }
            }
        }

        // Act 2 interactables must expose a (trigger) collider or the player cannot use them.
        for (int i = 0; i < roots.Length; i++)
        {
            foreach (var behaviour in roots[i].GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null) continue;
                if (!(behaviour is IInteractable) && !(behaviour is PickupItem)) continue;
                if (!IsAct2Path(behaviour.transform)) continue;
                if (HasUsableCollider(behaviour)) continue;
                act2NoCollider++;
                sb.AppendLine("NO COLLIDER: " + GetPath(behaviour.transform) + " | " + behaviour.GetType().Name);
            }
        }

        // Route blocker check (CrashStart -> RangePost1) to catch invisible walls.
        var crash = GameObject.Find("CrashStart");
        var post = GameObject.Find("RangePost1");
        if (crash != null && post != null)
        {
            Vector2 from = new Vector2(crash.transform.position.x, crash.transform.position.z);
            Vector2 to = new Vector2(post.transform.position.x, post.transform.position.z);
            int blockers = 0;
            for (int i = 0; i < roots.Length; i++)
            {
                foreach (var col in roots[i].GetComponentsInChildren<Collider>(true))
                {
                    if (col == null || !col.enabled || col.isTrigger) continue;
                    if (col is TerrainCollider) continue;
                    var go = col.gameObject;
                    string n = go.name.ToLowerInvariant();
                    string path = GetPath(go.transform).ToLowerInvariant();
                    if (n.Contains("player") || path.Contains("rangepost1") || path.Contains("act1systems") || path.Contains("guidepath") ||
                        path.Contains("item_") || n.Contains("trigger") || n.Contains("spawn") || n.Contains("deer"))
                        continue;
                    Bounds b = col.bounds;
                    Vector2 center2 = new Vector2(b.center.x, b.center.z);
                    Vector2 segClosest = ClosestPointOnSegment(center2, from, to);
                    Vector2 boundsClosest = new Vector2(Mathf.Clamp(segClosest.x, b.min.x, b.max.x), Mathf.Clamp(segClosest.y, b.min.z, b.max.z));
                    float dist = Vector2.Distance(segClosest, boundsClosest);
                    if (dist <= 2.5f)
                    {
                        blockers++;
                        sb.AppendLine("ROUTE_BLOCKER: " + GetPath(go.transform) + " | " + col.GetType().Name + " | dist=" + dist.ToString("F2"));
                    }
                }
            }
            sb.AppendLine("[Act1Audit] Route blockers (CrashStart->RangePost1, <=2.5m): " + blockers);
        }

        sb.AppendLine($"[Act1Audit] Summary: FLOATING={floating} SUNK={sunk} MISSING_SCRIPT={missing}");
        sb.AppendLine($"[Act2Audit] Act 2: FLOATING={act2Floating} SUNK={act2Sunk} MISSING_SCRIPT={act2Missing} NO_COLLIDER={act2NoCollider}");
        Debug.Log(sb.ToString());
        EditorUtility.DisplayDialog("Act 1 Scene Audit", $"FLOATING={floating}\nSUNK={sunk}\nMISSING SCRIPT={missing}\n\nAct 2: FLOATING={act2Floating} SUNK={act2Sunk} MISSING SCRIPT={act2Missing} NO COLLIDER={act2NoCollider}\n\nDetails printed to Console.", "OK");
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

    static bool IsAct2Path(Transform t)
    {
        string path = GetPath(t);
        return path == "IslandActs/Act2" || path.StartsWith("IslandActs/Act2/") ||
               path == "Act2" || path.StartsWith("Act2/");
    }

    static bool HasUsableCollider(MonoBehaviour behaviour)
    {
        Transform current = behaviour.transform;
        while (current != null)
        {
            Collider[] colliders = current.GetComponents<Collider>();
            for (int i = 0; i < colliders.Length; i++)
                if (colliders[i] != null && colliders[i].enabled) return true;
            current = current.parent;
        }

        Collider[] children = behaviour.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < children.Length; i++)
            if (children[i] != null && children[i].enabled) return true;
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

    static Vector2 ClosestPointOnSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 0.0001f) return a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        return a + ab * t;
    }

    [MenuItem("LastSignal/Diagnose Act 1 Route")]
    public static void DiagnoseIslandAct1Route()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!EditorApplication.isPlaying && scene.path != "Assets/_Project/Scenes/Island_Act1.unity")
            scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Island_Act1.unity", OpenSceneMode.Single);

        var sb = new StringBuilder();
        sb.AppendLine("[RouteDiag] Scene: " + scene.path + " isPlaying=" + EditorApplication.isPlaying);

        var playerRoot = GameObject.Find("FPP_Player");
        var fpc = Object.FindAnyObjectByType<StarterAssets.FirstPersonController>();
        var cc = Object.FindAnyObjectByType<CharacterController>();
        var intro = Object.FindAnyObjectByType<IntroTreeFall>();
        var crash = GameObject.Find("CrashStart");
        var post = GameObject.Find("RangePost1");
        var terrain = Object.FindAnyObjectByType<Terrain>();

        sb.AppendLine($"[RouteDiag] PlayerRoot={(playerRoot ? playerRoot.transform.position.ToString() : "null")} FPC={(fpc ? $"{fpc.transform.position} move={fpc.MoveSpeed} sprint={fpc.SprintSpeed} grounded={fpc.Grounded}" : "null")} CC={(cc ? $"{cc.transform.position} r={cc.radius} h={cc.height} slope={cc.slopeLimit} step={cc.stepOffset}" : "null")}");
        sb.AppendLine($"[RouteDiag] CrashStart={(crash ? crash.transform.position.ToString() : "null")} RangePost1={(post ? post.transform.position.ToString() : "null")} Intro={(intro ? intro.gameObject.name : "null")} BlocksGameplay={Act1FlowManager.BlocksGameplay} TimeScale={Time.timeScale}");

        if (terrain != null && terrain.terrainData != null)
        {
            var tc = terrain.GetComponent<TerrainCollider>();
            sb.AppendLine($"[RouteDiag] Terrain pos={terrain.transform.position} size={terrain.terrainData.size} treeInstances={terrain.terrainData.treeInstanceCount} tc.enabled={(tc ? tc.enabled : false)}");
        }

        if (crash != null && post != null)
        {
            Vector3 pFrom = crash.transform.position;
            Vector3 pTo = post.transform.position;
            Vector2 from = new Vector2(pFrom.x, pFrom.z);
            Vector2 to = new Vector2(pTo.x, pTo.z);

            var allCols = Object.FindObjectsByType<Collider>(FindObjectsInactive.Include);
            sb.AppendLine($"[RouteDiag] Total colliders in scene: {allCols.Length}");
            foreach (var col in allCols)
            {
                if (col is TerrainCollider) continue;
                Bounds b = col.bounds;
                Vector2 center2 = new Vector2(b.center.x, b.center.z);
                Vector2 segClosest = ClosestPointOnSegment(center2, from, to);
                Vector2 boundsClosest = new Vector2(Mathf.Clamp(segClosest.x, b.min.x, b.max.x), Mathf.Clamp(segClosest.y, b.min.z, b.max.z));
                float dist = Vector2.Distance(segClosest, boundsClosest);
                if (dist <= 15f)
                {
                    sb.AppendLine($"[RouteDiag] COL dist={dist:F2}m enabled={col.enabled} activeInH={col.gameObject.activeInHierarchy} trigger={col.isTrigger} layer={LayerMask.LayerToName(col.gameObject.layer)}({col.gameObject.layer}) type={col.GetType().Name} center={b.center} size={b.size} path={GetPath(col.transform)}");
                }
            }

            if (terrain != null && terrain.terrainData != null)
            {
                var trees = terrain.terrainData.treeInstances;
                Vector3 tPos = terrain.transform.position;
                Vector3 tSize = terrain.terrainData.size;
                int treeHits = 0;
                for (int i = 0; i < trees.Length; i++)
                {
                    Vector3 wp = new Vector3(tPos.x + trees[i].position.x * tSize.x, tPos.y + trees[i].position.y * tSize.y, tPos.z + trees[i].position.z * tSize.z);
                    float d = Vector2.Distance(new Vector2(wp.x, wp.z), ClosestPointOnSegment(new Vector2(wp.x, wp.z), from, to));
                    if (d <= 6f)
                    {
                        treeHits++;
                        if (treeHits <= 20)
                            sb.AppendLine($"[RouteDiag] TERRAIN_TREE idx={i} proto={trees[i].prototypeIndex} pos={wp} dist={d:F2}");
                    }
                }
                sb.AppendLine($"[RouteDiag] Terrain trees within 6m of corridor: {treeHits}");

                float maxSlope = 0f;
                float totalDist = Vector2.Distance(from, to);
                int steps = Mathf.CeilToInt(totalDist);
                for (int s = 0; s <= steps; s++)
                {
                    float t = s / (float)steps;
                    Vector2 p2 = Vector2.Lerp(from, to, t);
                    float y = terrain.SampleHeight(new Vector3(p2.x, 0f, p2.y)) + terrain.transform.position.y;
                    Vector3 nrm = terrain.terrainData.GetInterpolatedNormal((p2.x - terrain.transform.position.x) / terrain.terrainData.size.x, (p2.y - terrain.transform.position.z) / terrain.terrainData.size.z);
                    float slope = Vector3.Angle(Vector3.up, nrm);
                    if (slope > maxSlope) maxSlope = slope;
                    if (slope > 35f)
                        sb.AppendLine($"[RouteDiag] STEEP_SLOPE s={s}m pos=({p2.x:F1},{y:F1},{p2.y:F1}) slope={slope:F1}deg");
                }
                sb.AppendLine($"[RouteDiag] Path distance={totalDist:F1}m maxSlope={maxSlope:F1}deg");

                Physics.SyncTransforms();
                for (int s = 0; s < steps; s++)
                {
                    Vector2 pA = Vector2.Lerp(from, to, s / (float)steps);
                    Vector2 pB = Vector2.Lerp(from, to, (s + 1) / (float)steps);
                    float yA = terrain.SampleHeight(new Vector3(pA.x, 0f, pA.y)) + terrain.transform.position.y;
                    float yB = terrain.SampleHeight(new Vector3(pB.x, 0f, pB.y)) + terrain.transform.position.y;
                    Vector3 p1 = new Vector3(pA.x, yA + 0.55f, pA.y);
                    Vector3 p2 = new Vector3(pA.x, yA + 1.45f, pA.y);
                    Vector3 dir = new Vector3(pB.x - pA.x, yB - yA, pB.y - pA.y);
                    float len = dir.magnitude;
                    if (len > 0.01f)
                    {
                        var hits = Physics.CapsuleCastAll(p1, p2, 0.45f, dir / len, len, ~0, QueryTriggerInteraction.Ignore);
                        foreach (var h in hits)
                        {
                            if (h.collider is TerrainCollider) continue;
                            if (cc != null && h.collider.transform.IsChildOf(cc.transform)) continue;
                            sb.AppendLine($"[RouteDiag] PHYS_HIT step={s}m col={GetPath(h.collider.transform)} ({h.collider.GetType().Name}) point={h.point}");
                        }
                    }
                }
            }
        }

        string report = sb.ToString();
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/RouteDiag.txt", report);
        Debug.Log(report);
    }
}
