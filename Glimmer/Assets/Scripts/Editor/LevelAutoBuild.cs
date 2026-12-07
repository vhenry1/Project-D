using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

// Keeps the built levels (2 and 3) up to date with LevelBuilder. Each level's root object
// has a unique name, like "Level 3 - Lantern Heights". When the editor loads and a level's
// scene doesn't have that name yet (it's empty or was built by an older layout), this
// rebuilds it once, then reopens whatever scene you had open.
// Level 1 is never rebuilt automatically, because it has hand-made changes.
// To rebuild by hand: Glimmer > Rebuild Level 2 / Rebuild Level 3.
[InitializeOnLoad]
public static class LevelAutoBuild
{
    static LevelAutoBuild()
    {
        EditorApplication.delayCall += TryBuild;
    }

    private static void TryBuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            return;
        }
        bool askedToSave = false;
        foreach ((string scenePath, string rootName) in LevelBuilder.AutoBuiltLevels())
        {
            if (!File.Exists(scenePath) || File.ReadAllText(scenePath).Contains("m_Name: " + rootName))
            {
                continue; // already up to date
            }
            // Asks to save your open scenes first, if they have changes. Cancel skips the build for now.
            if (!askedToSave)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                askedToSave = true;
            }
            LevelBuilder.BuildAndReturn(scenePath);
        }
    }
}
