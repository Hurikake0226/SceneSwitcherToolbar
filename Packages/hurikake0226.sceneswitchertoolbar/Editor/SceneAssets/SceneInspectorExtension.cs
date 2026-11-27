#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public enum SceneType
{
    Default = 0,
    Single = 1,
    Additive = 2,
    None = 3,
}

[InitializeOnLoad]
public static class SceneInspectorExtension
{
    static SceneInspectorExtension()
    {
        Editor.finishedDefaultHeaderGUI += OnPostHeaderGUI;
    }

    static void OnPostHeaderGUI(Editor editor)
    {
        if (!(editor.target is SceneAsset scene)) return;

        var entry = SceneDatabaseUtility.FindOrDescribeScene(scene);

        EditorGUI.BeginChangeCheck();

        GUILayout.Space(4);
        EditorGUILayout.BeginHorizontal();

        bool sceneSwitch = EditorGUILayout.ToggleLeft(
            "Scene Switch",
            entry.sceneSwitch,
            GUILayout.Width(95)
        );

        EditorGUI.BeginDisabledGroup(!sceneSwitch);

        var currentMode = (SceneType)EditorGUILayout.EnumPopup(
            sceneSwitch ? (SceneType)entry.mode : SceneType.Default,
            GUILayout.ExpandWidth(true)
        );

        EditorGUI.EndDisabledGroup();
        EditorGUILayout.EndHorizontal();

        if (EditorGUI.EndChangeCheck())
        {
            SceneDatabaseUtility.SaveEntry(entry.guid, scene.name, sceneSwitch, currentMode);
        }
    }
}
#endif
