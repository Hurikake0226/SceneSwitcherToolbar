#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace SceneSwitcherToolbar
{
    // Retain the original script identity so existing .asset files can be migrated.
    public class FavoriteSceneSettings : ScriptableObject
    {
        public FavoriteSceneSettingsSave[] favoriteScenes;
    }
}

[System.Serializable]
public class FavoriteSceneSettingsSave
{
    public string favoriteName;
    public SceneAsset activeScene;
    public SceneAsset[] additiveScene;
}
#endif
