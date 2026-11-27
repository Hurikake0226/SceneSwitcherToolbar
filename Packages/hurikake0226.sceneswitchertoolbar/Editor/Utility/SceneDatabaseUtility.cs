#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using SceneSwitcherToolbar;
using UnityEditor;

[Serializable]
internal sealed class SceneDatabaseData
{
    public string name;
    public List<SceneEntry> scenes = new List<SceneEntry>();
}

public static class SceneDatabaseUtility
{
    private const string LegacyPathKey = "SceneSwitcher_DB_PATH";
    private const string DefaultName = "SceneDatabase";

    internal static SceneDatabaseData GetDatabase()
    {
        var settings = SceneSwitcherSettingsStore.Current;
        return settings?.databases[settings.currentDatabase];
    }

    public static string GetCurrentDatabasePath() => SceneSwitcherSettingsStore.FilePath;

    internal static SceneEntry FindOrDescribeScene(SceneAsset scene)
    {
        string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(scene));
        return GetDatabase()?.scenes.Find(entry => entry.guid == guid)
            ?? new SceneEntry { guid = guid, sceneName = scene.name };
    }

    internal static void SaveEntry(string guid, string sceneName, bool enabled, SceneType mode)
    {
        SceneSwitcherSettingsStore.Update(settings =>
        {
            var scenes = settings.databases[settings.currentDatabase].scenes;
            var entry = scenes.Find(item => item.guid == guid);
            if (entry == null)
            {
                entry = new SceneEntry { guid = guid };
                scenes.Add(entry);
            }

            entry.sceneName = sceneName;
            entry.sceneSwitch = enabled;
            entry.mode = (int)mode;
            return true;
        });
    }

    internal static void ImportLegacy(SceneSwitcherSettings settings)
    {
        string selectedPath = EditorPrefs.GetString(LegacyPathKey, "").Replace('\\', '/');
        foreach (string path in AssetDatabase.FindAssets("t:SceneDatabase")
                     .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal))
        {
            var asset = AssetDatabase.LoadAssetAtPath<SceneDatabase>(path);
            if (asset == null) continue;

            if (path == selectedPath) settings.currentDatabase = settings.databases.Count;
            settings.databases.Add(new SceneDatabaseData
            {
                name = asset.name,
                scenes = asset.scenes ?? new List<SceneEntry>()
            });
        }

        if (settings.databases.Count == 0)
            settings.databases.Add(new SceneDatabaseData { name = DefaultName });
    }
}
#endif
