#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace SceneSwitcherToolbar.DropDownMenu.Menus
{
    public static class SceneOpenFavorite
    {
        public static void Build(GenericMenu menu)
        {
            var settings = FavoriteSceneSettingsProvider.LoadCurrent();
            if (settings == null) return;

            foreach (var favorite in settings.favoriteScenes)
            {
                if (favorite == null || string.IsNullOrEmpty(favorite.activeScene.GetPath()))
                    continue;

                menu.AddItem(
                    new GUIContent($"Favorite/{favorite.favoriteName}"),
                    false,
                    () => OpenScene(favorite)
                );
            }
        }

        private static void OpenScene(FavoriteScene favorite)
        {
            string activePath = favorite.activeScene.GetPath();
            if (string.IsNullOrEmpty(activePath) || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EditorSceneManager.OpenScene(activePath, OpenSceneMode.Single);

            if (favorite.additiveScene == null)
                return;

            foreach (var scene in favorite.additiveScene)
            {
                string path = scene.GetPath();
                if (!string.IsNullOrEmpty(path))
                    EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }
        }
    }
}
#endif
