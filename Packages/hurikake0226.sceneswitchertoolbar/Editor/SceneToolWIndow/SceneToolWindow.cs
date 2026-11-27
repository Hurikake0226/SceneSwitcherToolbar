#if UNITY_EDITOR
using System.Linq;
using SceneSwitcherToolbar;
using SceneSwitcherToolbar.FavoriteSettingWindow;
using UnityEditor;
using UnityEngine;

public class SceneToolWindow : EditorWindow
{
    private const float LeftWidth = 180f;
    private readonly string[] _menus = { "Scene Database", "Favorite Presets" };
    private readonly FavoritePresetGUI _presets = new FavoritePresetGUI();

    private int _menuIndex;
    private Vector2 _sceneScroll;
    private bool _showOnlyEnabled;

    [MenuItem("Tools/SceneSwitcherToolbar/Scene Tool")]
    public static void Open()
    {
        GetWindow<SceneToolWindow>("Scene Tool");
    }

    private void OnGUI()
    {
        EditorGUILayout.BeginHorizontal();

        DrawMenu();
        EditorGUILayout.BeginVertical();
        if (_menuIndex == 0)
            DrawSceneDatabase();
        else
            _presets.Draw();
        EditorGUILayout.EndVertical();

        EditorGUILayout.EndHorizontal();
    }

    private void OnDisable()
    {
        _presets.Dispose();
    }

    private void DrawMenu()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(LeftWidth));
        GUILayout.Space(5);

        for (int i = 0; i < _menus.Length; i++)
        {
            if (GUILayout.Toggle(_menuIndex == i, _menus[i], "Button"))
                _menuIndex = i;
        }

        GUILayout.FlexibleSpace();
        EditorGUILayout.EndVertical();
    }

    private void DrawSceneDatabase()
    {
        var settings = SceneSwitcherSettingsStore.Current;
        EditorGUILayout.LabelField("Path", SceneDatabaseUtility.GetCurrentDatabasePath(), EditorStyles.miniLabel);
        if (SceneSwitcherSettingsStore.Error != null)
            EditorGUILayout.HelpBox(SceneSwitcherSettingsStore.Error, MessageType.Error);
        if (settings == null) return;

        DrawDatabaseSelector(settings);

        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        _showOnlyEnabled = GUILayout.Toggle(_showOnlyEnabled, "Enabled Only", EditorStyles.toolbarButton);
        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();

        _sceneScroll = EditorGUILayout.BeginScrollView(_sceneScroll);
        foreach (var sceneData in SceneSwitcherUtility.GetConfiguredScenes())
        {
            if (_showOnlyEnabled && !sceneData.IsSwitchEnabled) continue;

            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(sceneData.assetData.path);
            if (scene != null) DrawSceneRow(sceneData.entry, scene);
        }
        EditorGUILayout.EndScrollView();
    }

    private static void DrawDatabaseSelector(SceneSwitcherSettings settings)
    {
        EditorGUILayout.BeginHorizontal();

        int index = EditorGUILayout.Popup("Database", settings.currentDatabase,
            settings.databases.Select(database => database.name).ToArray());

        if (index >= 0 && index != settings.currentDatabase)
        {
            SceneSwitcherSettingsStore.Update(updated =>
            {
                updated.currentDatabase = index;
                return true;
            });
        }

        if (GUILayout.Button("New", GUILayout.Width(60)))
        {
            SceneSwitcherSettingsStore.Update(updated =>
            {
                int number = updated.databases.Count + 1;
                string name;
                do { name = $"SceneDatabase {number++}"; }
                while (updated.databases.Any(database => database.name == name));

                updated.currentDatabase = updated.databases.Count;
                updated.databases.Add(new SceneDatabaseData { name = name });
                return true;
            });
        }

        EditorGUILayout.EndHorizontal();

        var database = SceneDatabaseUtility.GetDatabase();
        string databaseName = EditorGUILayout.DelayedTextField("Name", database.name).Trim();
        if (!string.IsNullOrEmpty(databaseName) && databaseName != database.name)
        {
            SceneSwitcherSettingsStore.Update(updated =>
            {
                updated.databases[updated.currentDatabase].name = databaseName;
                return true;
            });
        }
    }

    private static void DrawSceneRow(SceneEntry entry, SceneAsset scene)
    {
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button(scene.name, GUILayout.Width(200)))
            Selection.activeObject = scene;

        EditorGUI.BeginChangeCheck();
        bool sceneSwitch = EditorGUILayout.Toggle(entry.sceneSwitch, GUILayout.Width(20));
        SceneType mode;
        using (new EditorGUI.DisabledScope(!sceneSwitch))
        {
            mode = (SceneType)EditorGUILayout.EnumPopup(
                sceneSwitch ? (SceneType)entry.mode : SceneType.Default,
                GUILayout.Width(100));
        }
        if (EditorGUI.EndChangeCheck())
            SceneDatabaseUtility.SaveEntry(entry.guid, scene.name, sceneSwitch, mode);

        EditorGUILayout.EndHorizontal();
    }
}
#endif
