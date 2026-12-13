using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ActHandoffTools
{
    [MenuItem("LastSignal/Act Hand-off Test")]
    public static void LogActHandoffState()
    {
        var sb = new StringBuilder();
        Scene scene = SceneManager.GetActiveScene();
        sb.AppendLine($"[ActHandoffTest] Scene='{scene.name}' (Playing={EditorApplication.isPlaying})");

        GameObject islandActs = GameObject.Find("IslandActs");
        if (islandActs == null)
        {
            sb.AppendLine("  IslandActs: <missing>");
        }
        else
        {
            sb.AppendLine($"  IslandActs: activeSelf={islandActs.activeSelf}, children={islandActs.transform.childCount}");
            for (int i = 0; i < islandActs.transform.childCount; i++)
            {
                Transform child = islandActs.transform.GetChild(i);
                sb.AppendLine($"    - {child.name}: activeSelf={child.gameObject.activeSelf}, activeInHierarchy={child.gameObject.activeInHierarchy}");
            }
        }

        ZoneActivator[] activators = Object.FindObjectsByType<ZoneActivator>(FindObjectsInactive.Include);
        sb.AppendLine($"  ZoneActivators: {activators.Length}");
        for (int i = 0; i < activators.Length; i++)
        {
            ZoneActivator activator = activators[i];
            sb.AppendLine($"    [{i}] {activator.gameObject.name} (active={activator.gameObject.activeInHierarchy}, enabled={activator.enabled})");
            var so = new SerializedObject(activator);
            SerializedProperty zonesProp = so.FindProperty("zones");
            if (zonesProp == null)
                continue;

            for (int z = 0; z < zonesProp.arraySize; z++)
            {
                SerializedProperty zone = zonesProp.GetArrayElementAtIndex(z);
                string zName = zone.FindPropertyRelative("name")?.stringValue ?? "<unnamed>";
                int modeIdx = zone.FindPropertyRelative("mode")?.enumValueIndex ?? 0;
                string mode = ((ZoneActivator.ZoneMode)modeIdx).ToString();
                bool unlocked = zone.FindPropertyRelative("storyUnlocked")?.boolValue ?? false;
                float actR = zone.FindPropertyRelative("activateRadius")?.floatValue ?? 0f;
                float deactR = zone.FindPropertyRelative("deactivateRadius")?.floatValue ?? 0f;
                var center = zone.FindPropertyRelative("center")?.objectReferenceValue as Transform;
                var target = zone.FindPropertyRelative("target")?.objectReferenceValue as GameObject;
                string centerPos = center != null ? center.position.ToString("F1") : "null";
                string targetState = target != null ? $"{target.name}(active={target.activeSelf})" : "null";
                sb.AppendLine($"      Zone '{zName}': mode={mode}, unlocked={unlocked}, center={centerPos}, r={actR:0}/{deactR:0}, target={targetState}");
            }
        }

        GameStateManager gsm = GameStateManager.Instance;
        sb.AppendLine(gsm != null
            ? $"  GameStateManager: CurrentAct={gsm.CurrentAct}, Act1Done={gsm.Act1Done}, Act2Done={gsm.Act2Done}, SurvivalDrain={gsm.SurvivalDrainStarted}"
            : "  GameStateManager: <null>");

        Act1FlowManager act1 = Object.FindAnyObjectByType<Act1FlowManager>(FindObjectsInactive.Include);
        sb.AppendLine(act1 != null
            ? $"  Act1FlowManager: active={act1.gameObject.activeInHierarchy}, enabled={act1.enabled}, BlocksGameplay={Act1FlowManager.BlocksGameplay}"
            : "  Act1FlowManager: <none>");

        Act2IslandFlowManager act2 = Object.FindAnyObjectByType<Act2IslandFlowManager>(FindObjectsInactive.Include);
        sb.AppendLine(act2 != null
            ? $"  Act2IslandFlowManager: active={act2.gameObject.activeInHierarchy}, enabled={act2.enabled}, IsStarted={act2.IsStarted}, Phase={act2.CurrentPhaseName}"
            : "  Act2IslandFlowManager: <none>");

        GameObject objTextGo = GameObject.Find("ObjectiveText");
        TMP_Text objText = objTextGo != null ? objTextGo.GetComponent<TMP_Text>() : null;
        sb.AppendLine(objText != null
            ? $"  CurrentObjective: {objText.text.Replace("\n", " | ")}"
            : "  CurrentObjective: <ObjectiveText not found>");

        Debug.Log(sb.ToString());
    }

    [MenuItem("LastSignal/Force Start Act 2")]
    public static void ForceStartAct2()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("LastSignal > Force Start Act 2 can only be used in Play Mode.");
            return;
        }

        GameStateManager gsm = GameStateManager.Instance;
        if (gsm != null)
        {
            gsm.GrantGear("Map");
            gsm.GrantGear("Compass");
            gsm.MarkSurvivalDrainStarted();
            gsm.MarkAct1Done();
        }

        Act2IslandFlowManager act2 = Act2IslandFlowManager.Instance != null
            ? Act2IslandFlowManager.Instance
            : Object.FindAnyObjectByType<Act2IslandFlowManager>(FindObjectsInactive.Include);

        if (act2 == null)
        {
            Debug.LogError("Force Start Act 2 failed: Act2IslandFlowManager not found in the open scene.");
            return;
        }

        act2.gameObject.SetActive(true);
        act2.enabled = true;
        act2.BeginAct2();
        Debug.Log("[ForceStartAct2] Act1Done set and Act 2 started.");
    }
}
