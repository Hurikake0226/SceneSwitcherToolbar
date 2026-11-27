#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.PackageManager;
using UnityEngine;

namespace SceneSwitcherToolbar
{
    [Serializable]
    internal sealed class SceneSwitcherSettings
    {
        public int version;
        public int currentDatabase;
        public int currentFavoritePreset = -1;
        public List<SceneDatabaseData> databases = new List<SceneDatabaseData>();
        public List<FavoritePreset> favoritePresets = new List<FavoritePreset>();
    }

    internal static class SceneSwitcherSettingsStore
    {
        private const int FileVersion = 1;
        private const string FileName = "SceneSwitcherToolbar.json";
        private const string PackagePath = "Packages/hurikake0226.sceneswitchertoolbar/package.json";
        private static readonly string ProjectSettingsPath = Path.Combine("ProjectSettings", FileName);
        private static SceneSwitcherSettings _settings;

        public static string FilePath => Path.GetRelativePath(ProjectRoot, StoragePath).Replace('\\', '/');
        public static string Error { get; private set; }
        public static SceneSwitcherSettings Current => _settings ??= Load();

        private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        private static string StoragePath
        {
            get
            {
                var package = PackageInfo.FindForAssetPath(PackagePath);
                return package?.source == PackageSource.Embedded
                    ? Path.Combine(package.resolvedPath, "Settings~", FileName)
                    : Path.Combine(ProjectRoot, ProjectSettingsPath);
            }
        }

        public static bool Update(Func<SceneSwitcherSettings, bool> edit)
        {
            var current = Current;
            if (current == null) return false;

            var updated = JsonUtility.FromJson<SceneSwitcherSettings>(JsonUtility.ToJson(current));
            if (!edit(updated)) return true;
            if (!Write(StoragePath, updated)) return false;

            _settings = updated;
            return true;
        }

        private static SceneSwitcherSettings Load()
        {
            string path = StoragePath;
            string sourcePath = path;
            try
            {
                string json = ReadIfExists(sourcePath);
                string fallbackPath = Path.Combine(ProjectRoot, ProjectSettingsPath);
                if (json == null && sourcePath != fallbackPath)
                {
                    sourcePath = fallbackPath;
                    json = ReadIfExists(sourcePath);
                }

                if (json == null)
                {
                    var migrated = new SceneSwitcherSettings { version = FileVersion };
                    SceneDatabaseUtility.ImportLegacy(migrated);
                    FavoriteSceneSettingsProvider.ImportLegacy(migrated);
                    Write(path, migrated);
                    return migrated;
                }

                var settings = JsonUtility.FromJson<SceneSwitcherSettings>(json);
                if (settings == null || settings.version != FileVersion || settings.databases == null
                    || settings.databases.Count == 0 || settings.databases.Any(database => database?.scenes == null)
                    || settings.currentDatabase < 0 || settings.currentDatabase >= settings.databases.Count
                    || settings.favoritePresets == null || settings.favoritePresets.Any(preset => preset?.favoriteScenes == null)
                    || settings.currentFavoritePreset < -1 || settings.currentFavoritePreset >= settings.favoritePresets.Count)
                    throw new FormatException("Invalid or unsupported Scene Switcher settings file.");

                if (sourcePath != path) Write(path, settings);
                else Error = null;
                return settings;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                || exception is ArgumentException || exception is FormatException)
            {
                ReportError($"Could not read Scene Switcher settings at '{sourcePath}'. {exception.Message}");
                return null;
            }
        }

        private static string ReadIfExists(string path)
        {
            try { return File.ReadAllText(path); }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }

        private static bool Write(string path, SceneSwitcherSettings settings)
        {
            string temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temporaryPath, JsonUtility.ToJson(settings, true) + Environment.NewLine);

                if (File.Exists(path)) File.Replace(temporaryPath, path, null);
                else File.Move(temporaryPath, path);

                Error = null;
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                ReportError($"Could not save Scene Switcher settings at '{path}'. {exception.Message}");
                try { File.Delete(temporaryPath); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                return false;
            }
        }

        private static void ReportError(string message)
        {
            if (Error != message) Debug.LogError(message);
            Error = message;
        }
    }
}
#endif
