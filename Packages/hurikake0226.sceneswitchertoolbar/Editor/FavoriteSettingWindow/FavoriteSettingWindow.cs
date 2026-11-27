#if UNITY_EDITOR
using UnityEditor;

namespace SceneSwitcherToolbar.FavoriteSettingWindow
{
    public class FavoriteSettingWindow : EditorWindow
    {
        private const string MenuPath = "Tools/SceneSwitcherToolbar/Favorite Setting";
        private readonly FavoritePresetGUI _presets = new FavoritePresetGUI();

        [MenuItem(MenuPath)]
        public static void Open()
        {
            GetWindow<FavoriteSettingWindow>("Favorite Setting");
        }

        private void OnGUI()
        {
            _presets.Draw();
        }

        private void OnDisable()
        {
            _presets.Dispose();
        }
    }
}
#endif
