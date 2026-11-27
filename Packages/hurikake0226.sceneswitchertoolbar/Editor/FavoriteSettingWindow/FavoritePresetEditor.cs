#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SceneSwitcherToolbar.FavoriteSettingWindow
{
    // A temporary binding target for the array editor and Unity's Undo system.
    internal sealed class FavoritePresetEditor : ScriptableObject
    {
        public FavoriteScene[] favoriteScenes;

        public void Bind(FavoritePreset preset)
        {
            favoriteScenes = JsonUtility.FromJson<FavoritePreset>(JsonUtility.ToJson(preset)).favoriteScenes;
        }

        public string GetJson(string presetName)
        {
            return JsonUtility.ToJson(new FavoritePreset { name = presetName, favoriteScenes = favoriteScenes });
        }
    }

    internal sealed class FavoritePresetGUI
    {
        private static readonly Dictionary<int, FavoritePresetEditor> Editors = new Dictionary<int, FavoritePresetEditor>();

        private Vector2 _scroll;
        private SerializedObject _serializedEditor;
        private SerializedProperty _favoriteScenes;

        static FavoritePresetGUI()
        {
            Undo.undoRedoPerformed += SaveEditedPresets;
        }

        public void Draw()
        {
            var settings = SceneSwitcherSettingsStore.Current;
            if (SceneSwitcherSettingsStore.Error != null)
                EditorGUILayout.HelpBox(SceneSwitcherSettingsStore.Error, MessageType.Error);
            if (settings == null) return;

            DrawPresetSelector(settings);

            // Keep both editor windows in sync with the preset selected in either window.
            settings = SceneSwitcherSettingsStore.Current;
            int index = settings.currentFavoritePreset;
            if (index < 0)
            {
                EditorGUILayout.HelpBox("Create a preset to save favorite scenes.", MessageType.Info);
                return;
            }

            var preset = settings.favoritePresets[index];
            string name = EditorGUILayout.DelayedTextField("Name", preset.name).Trim();
            if (!string.IsNullOrEmpty(name) && name != preset.name)
            {
                SceneSwitcherSettingsStore.Update(updated =>
                {
                    updated.favoritePresets[index].name = name;
                    return true;
                });
            }

            if (!Editors.TryGetValue(index, out var editor))
            {
                editor = ScriptableObject.CreateInstance<FavoritePresetEditor>();
                editor.hideFlags = HideFlags.HideAndDontSave;
                editor.Bind(preset);
                Editors.Add(index, editor);
            }

            if (_serializedEditor?.targetObject != editor)
            {
                _serializedEditor?.Dispose();
                _serializedEditor = new SerializedObject(editor);
                _favoriteScenes = _serializedEditor.FindProperty(nameof(FavoritePresetEditor.favoriteScenes));
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            _serializedEditor.Update();
            EditorGUILayout.PropertyField(_favoriteScenes, true);
            bool changed = _serializedEditor.ApplyModifiedProperties();
            EditorGUILayout.EndScrollView();

            if (changed) SaveEditedPresets();
        }

        public void Dispose()
        {
            _serializedEditor?.Dispose();
            _serializedEditor = null;
            _favoriteScenes = null;
        }

        private static void DrawPresetSelector(SceneSwitcherSettings settings)
        {
            EditorGUILayout.BeginHorizontal();

            int index = EditorGUILayout.Popup("Preset", settings.currentFavoritePreset,
                settings.favoritePresets.Select(preset => preset.name).ToArray());

            if (index >= 0 && index != settings.currentFavoritePreset)
            {
                SceneSwitcherSettingsStore.Update(updated =>
                {
                    updated.currentFavoritePreset = index;
                    return true;
                });
            }

            if (GUILayout.Button("New", GUILayout.Width(60)))
            {
                SceneSwitcherSettingsStore.Update(updated =>
                {
                    int number = updated.favoritePresets.Count + 1;
                    string name;
                    do { name = $"Favorite Preset {number++}"; }
                    while (updated.favoritePresets.Any(preset => preset.name == name));

                    updated.currentFavoritePreset = updated.favoritePresets.Count;
                    updated.favoritePresets.Add(new FavoritePreset { name = name });
                    return true;
                });
            }

            EditorGUILayout.EndHorizontal();
        }

        private static void SaveEditedPresets()
        {
            if (Editors.Count == 0) return;

            bool saved = SceneSwitcherSettingsStore.Update(settings =>
            {
                bool changed = false;
                foreach (var pair in Editors)
                {
                    var preset = settings.favoritePresets[pair.Key];
                    string edited = pair.Value.GetJson(preset.name);
                    if (edited == JsonUtility.ToJson(preset)) continue;

                    preset.favoriteScenes = JsonUtility.FromJson<FavoritePreset>(edited).favoriteScenes;
                    changed = true;
                }

                return changed;
            });

            if (saved) return;
            var current = SceneSwitcherSettingsStore.Current;
            foreach (var pair in Editors)
                pair.Value.Bind(current.favoritePresets[pair.Key]);
        }
    }

    [CustomPropertyDrawer(typeof(FavoriteSceneReference))]
    internal sealed class FavoriteSceneReferenceDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var guid = property.FindPropertyRelative(nameof(FavoriteSceneReference.guid));
            var reference = new FavoriteSceneReference { guid = guid.stringValue };
            string path = reference.GetPath();
            var scene = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);

            label = EditorGUI.BeginProperty(position, label, property);
            EditorGUI.BeginChangeCheck();
            var selected = (SceneAsset)EditorGUI.ObjectField(position, label, scene, typeof(SceneAsset), false);
            if (EditorGUI.EndChangeCheck())
                guid.stringValue = FavoriteSceneReference.FromAsset(selected).guid;
            EditorGUI.EndProperty();
        }
    }
}
#endif
