#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;

namespace SceneSwitcherToolbar
{
    [Serializable]
    internal sealed class FavoritePreset
    {
        public string name;
        public FavoriteScene[] favoriteScenes = Array.Empty<FavoriteScene>();
    }

    [Serializable]
    internal sealed class FavoriteScene
    {
        public string favoriteName;
        public FavoriteSceneReference activeScene;
        public FavoriteSceneReference[] additiveScene;
    }

    [Serializable]
    internal struct FavoriteSceneReference
    {
        public string guid;

        public string GetPath()
        {
            return string.IsNullOrEmpty(guid) ? string.Empty : AssetDatabase.GUIDToAssetPath(guid);
        }

        public static FavoriteSceneReference FromAsset(SceneAsset scene)
        {
            return new FavoriteSceneReference
            {
                guid = scene == null ? string.Empty : AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(scene))
            };
        }
    }

    internal static class FavoriteSceneSettingsProvider
    {
        private const string LegacySelectionKey = "SceneSwitcher.LastFavoriteSettings";

        public static FavoritePreset LoadCurrent()
        {
            var settings = SceneSwitcherSettingsStore.Current;
            return settings == null || settings.currentFavoritePreset < 0
                ? null
                : settings.favoritePresets[settings.currentFavoritePreset];
        }

        internal static void ImportLegacy(SceneSwitcherSettings settings)
        {
            string selectedPath = EditorUserSettings.GetConfigValue(LegacySelectionKey);
            foreach (string path in AssetDatabase.FindAssets("t:FavoriteSceneSettings").Select(AssetDatabase.GUIDToAssetPath))
            {
                var asset = AssetDatabase.LoadAssetAtPath<FavoriteSceneSettings>(path);
                if (asset == null) continue;

                if (settings.currentFavoritePreset == -1 || path == selectedPath)
                    settings.currentFavoritePreset = settings.favoritePresets.Count;

                settings.favoritePresets.Add(new FavoritePreset
                {
                    name = asset.name,
                    favoriteScenes = (asset.favoriteScenes ?? Array.Empty<FavoriteSceneSettingsSave>())
                        .Where(favorite => favorite != null)
                        .Select(favorite => new FavoriteScene
                        {
                            favoriteName = favorite.favoriteName,
                            activeScene = FavoriteSceneReference.FromAsset(favorite.activeScene),
                            additiveScene = (favorite.additiveScene ?? Array.Empty<SceneAsset>())
                                .Select(FavoriteSceneReference.FromAsset).ToArray()
                        }).ToArray()
                });
            }
        }
    }
}
#endif
