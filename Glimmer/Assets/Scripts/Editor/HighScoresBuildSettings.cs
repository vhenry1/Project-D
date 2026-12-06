using System.Collections.Generic;
using System.IO;
using UnityEditor;

// Makes sure the HighScores scene is in the build list, so the main menu can load it.
[InitializeOnLoad]
public static class HighScoresBuildSettings
{
    private const string ScenePath = "Assets/Scenes/HighScores.unity";

    static HighScoresBuildSettings()
    {
        EditorApplication.delayCall += AddSceneIfMissing;
    }

    private static void AddSceneIfMissing()
    {
        if (!File.Exists(ScenePath)) return;
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(s => s.path == ScenePath)) return;
        // Right after LevelSelect, before the levels.
        int index = scenes.FindIndex(s => s.path.EndsWith("/LevelSelect.unity"));
        scenes.Insert(index >= 0 ? index + 1 : scenes.Count, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
