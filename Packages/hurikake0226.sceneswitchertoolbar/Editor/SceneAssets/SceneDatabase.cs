#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

// Retain the original script identity so existing .asset files can be migrated.
public class SceneDatabase : ScriptableObject
{
    public List<SceneEntry> scenes = new List<SceneEntry>();
}

[Serializable]
public class SceneEntry
{
    public string guid;
    public string sceneName;
    public bool sceneSwitch;
    public int mode;
    public string customPath;
}
#endif
