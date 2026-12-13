using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Act1InteractionTest
{
    private const float InteractionRange = 3.2f;

    [MenuItem("LastSignal/Act 1 Interaction Test")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject[] roots = scene.GetRootGameObjects();
        Transform spawn = FindPlayerSpawn(roots);
        Collider[] allColliders = Object.FindObjectsByType<Collider>(FindObjectsInactive.Include);
        var report = new StringBuilder();
        report.AppendLine("[Act1InteractionTest] Scene: " + scene.path);
        report.AppendLine("[Act1InteractionTest] Player spawn: " + (spawn != null ? spawn.position.ToString("F2") : "NOT FOUND"));

        int count = 0;
        int act2Count = 0;
        int act2NoCollider = 0;
        int act2EmptyCrate = 0;
        for (int i = 0; i < roots.Length; i++)
        {
            MonoBehaviour[] behaviours = roots[i].GetComponentsInChildren<MonoBehaviour>(true);
            for (int j = 0; j < behaviours.Length; j++)
            {
                MonoBehaviour behaviour = behaviours[j];
                if (behaviour == null || (!(behaviour is IInteractable) && !(behaviour is PickupItem)))
                    continue;

                count++;
                bool isAct2 = IsAct2Path(behaviour.transform);
                if (isAct2) act2Count++;
                List<Collider> colliders = GetRelevantColliders(behaviour);
                List<string> flags = GetFlags(behaviour, colliders, allColliders, spawn);
                if (isAct2 && flags.Contains("NO COLLIDER")) act2NoCollider++;
                if (isAct2 && flags.Contains("EMPTY CRATE")) act2EmptyCrate++;
                string distance = spawn != null
                    ? Vector3.Distance(spawn.position, behaviour.transform.position).ToString("F1") + "m"
                    : "unknown";
                var colliderInfo = new List<string>(colliders.Count);
                for (int c = 0; c < colliders.Count; c++)
                {
                    Collider col = colliders[c];
                    if (col != null)
                        colliderInfo.Add(col.GetType().Name + " enabled=" + col.enabled + " trigger=" + col.isTrigger);
                }

                report.AppendLine("[Act1InteractionTest] " + behaviour.GetType().Name
                    + " name='" + behaviour.gameObject.name + "' pos=" + behaviour.transform.position.ToString("F2")
                    + " collider=[" + (colliderInfo.Count > 0 ? string.Join(", ", colliderInfo.ToArray()) : "none")
                    + "] layer=" + LayerMask.LayerToName(behaviour.gameObject.layer) + "(" + behaviour.gameObject.layer
                    + ") distance=" + distance + " act2=" + isAct2 + " flags="
                    + (flags.Count > 0 ? string.Join(", ", flags.ToArray()) : "none"));
            }
        }

        report.AppendLine("[Act1InteractionTest] Total interactables: " + count);
        report.AppendLine("[Act2InteractionTest] Act 2 interactables: " + act2Count
            + " NO_COLLIDER=" + act2NoCollider + " EMPTY_CRATE=" + act2EmptyCrate);
        Debug.Log(report.ToString());
    }

    private static Transform FindPlayerSpawn(GameObject[] roots)
    {
        for (int i = 0; i < roots.Length; i++)
        {
            Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
            for (int j = 0; j < transforms.Length; j++)
            {
                if (transforms[j].name.IndexOf("Spawn_Player", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return transforms[j];
            }
        }

        for (int i = 0; i < roots.Length; i++)
        {
            CharacterController controller = roots[i].GetComponentInChildren<CharacterController>(true);
            if (controller != null)
                return controller.transform;
        }
        return null;
    }

    private static bool IsAct2Path(Transform t)
    {
        var stack = new Stack<string>();
        while (t != null) { stack.Push(t.name); t = t.parent; }
        string path = string.Join("/", stack);
        return path == "IslandActs/Act2" || path.StartsWith("IslandActs/Act2/") ||
               path == "Act2" || path.StartsWith("Act2/");
    }

    private static List<Collider> GetRelevantColliders(MonoBehaviour behaviour)
    {
        var colliders = new List<Collider>();
        Transform current = behaviour.transform;
        while (current != null && colliders.Count == 0)
        {
            colliders.AddRange(current.GetComponents<Collider>());
            current = current.parent;
        }
        if (colliders.Count == 0)
            colliders.AddRange(behaviour.GetComponentsInChildren<Collider>(true));
        return colliders;
    }

    private static List<string> GetFlags(MonoBehaviour behaviour, List<Collider> colliders,
        Collider[] allColliders, Transform spawn)
    {
        var flags = new List<string>();

        if (behaviour is SupplyCrate crate)
        {
            PickupItem[] cratePickups = crate.GetComponentsInChildren<PickupItem>(true);
            if (cratePickups.Length == 0)
                flags.Add("EMPTY CRATE");
        }

        if (colliders.Count == 0)
            flags.Add("NO COLLIDER");
        else
        {
            bool enabledCollider = false;
            bool enabledSolid = false;
            for (int i = 0; i < colliders.Count; i++)
            {
                Collider col = colliders[i];
                if (col == null || !col.enabled || !col.gameObject.activeInHierarchy)
                    continue;
                enabledCollider = true;
                if (!col.isTrigger)
                    enabledSolid = true;
            }
            if (!enabledSolid)
                flags.Add("TRIGGER-ONLY");
            if (!enabledCollider)
                flags.Add("UNREACHABLE (no active collider)");
        }

        if (spawn != null && Vector3.Distance(spawn.position, behaviour.transform.position) > InteractionRange)
            flags.Add("UNREACHABLE FROM SPAWN (>3.2m)");

        bool insideSolid = false;
        for (int i = 0; i < colliders.Count && !insideSolid; i++)
        {
            Collider target = colliders[i];
            if (target == null || !target.enabled)
                continue;
            Vector3 center = target.bounds.center;
            for (int j = 0; j < allColliders.Length; j++)
            {
                Collider other = allColliders[j];
                if (other == null || other == target || !other.enabled || other.isTrigger
                    || !other.gameObject.activeInHierarchy || other.transform == target.transform
                    || other.transform.IsChildOf(target.transform) || target.transform.IsChildOf(other.transform))
                    continue;
                if (other.bounds.Contains(center) && other.ClosestPoint(center) == center)
                {
                    insideSolid = true;
                    break;
                }
            }
        }
        if (insideSolid)
            flags.Add("INSIDE-SOLID");
        return flags;
    }
}
