using UnityEditor;
using UnityEngine;

/// <summary>Shared map asset and heading-camera wiring used by all act builders.</summary>
public static class MapEditorSetup
{
    private const string ConfigPath = "Assets/_Project/Settings/MapConfig.asset";

    public static void ConfigureSharedMap(MapUI mapUi, Transform player)
    {
        if (mapUi == null) return;
        MapConfig config = AssetDatabase.LoadAssetAtPath<MapConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<MapConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
        }

        Transform cameraTransform = null;
        if (player != null)
        {
            Camera childCamera = player.GetComponentInChildren<Camera>(true);
            if (childCamera != null) cameraTransform = childCamera.transform;
        }
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

        SerializedObject serializedMap = new SerializedObject(mapUi);
        serializedMap.FindProperty("mapConfig").objectReferenceValue = config;
        serializedMap.FindProperty("headingCamera").objectReferenceValue = cameraTransform;
        serializedMap.ApplyModifiedPropertiesWithoutUndo();
    }
}
