#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using SceneSwitcherToolbar;
using UnityEditor;

public class SceneDatabaseCleanup : AssetPostprocessor
{
    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        bool sceneDeleted = deleted.Any(IsScenePath);
        var renamedScenes = moved.Where(IsScenePath)
            .ToDictionary(AssetDatabase.AssetPathToGUID, Path.GetFileNameWithoutExtension);

        if (!sceneDeleted && renamedScenes.Count == 0) return;

        var validGuids = sceneDeleted ? AssetDatabase.FindAssets("t:Scene").ToHashSet() : null;
        SceneSwitcherSettingsStore.Update(settings =>
        {
            bool changed = false;
            foreach (var database in settings.databases)
            {
                if (validGuids != null && database.scenes.RemoveAll(entry => !validGuids.Contains(entry.guid)) > 0)
                    changed = true;

                foreach (var entry in database.scenes)
                {
                    if (!renamedScenes.TryGetValue(entry.guid, out string name) || entry.sceneName == name) continue;
                    entry.sceneName = name;
                    changed = true;
                }
            }

            return changed;
        });
    }

    private static bool IsScenePath(string path) => path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase);
}
#endif
