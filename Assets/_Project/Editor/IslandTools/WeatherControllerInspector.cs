using LastSignal.Weather;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(WeatherController))]
public sealed class WeatherControllerInspector : Editor
{
    static float previewHour = 14f;
    static WeatherState previewWeather = WeatherState.Clear;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Preview changes the open scene environment only while these controls are adjusted. It is restored when the preview is cleared or this Inspector closes.", MessageType.Info);

        EditorGUI.BeginChangeCheck();
        previewHour = EditorGUILayout.Slider("Preview Time (hours)", previewHour, 0f, 24f);
        previewWeather = (WeatherState)EditorGUILayout.EnumPopup("Preview Weather", previewWeather);
        if (EditorGUI.EndChangeCheck() && !Application.isPlaying)
        {
            foreach (Object item in targets)
                ((WeatherController)item).PreviewFromEditor(previewHour, previewWeather);
        }

        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            if (GUILayout.Button("Clear Preview"))
                ClearPreview();
        }
    }

    void OnDisable()
    {
        ClearPreview();
    }

    void ClearPreview()
    {
        foreach (Object item in targets)
        {
            if (item != null)
                ((WeatherController)item).ClearEditorPreview();
        }
    }
}
