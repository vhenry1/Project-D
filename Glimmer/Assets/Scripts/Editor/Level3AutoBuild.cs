using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

// Level 3's scene starts out empty (just a camera). The first time the editor loads this
// script, it builds the level automatically with LevelBuilder, then reopens whatever scene
// you had open. After that it does nothing; use Glimmer > Rebuild Level 3 to build it again.
[InitializeOnLoad]
public static class Level3AutoBuild
{
    static Level3AutoBuild()
    {
        EditorApplication.delayCall += TryBuild;
    }

    private static void TryBuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            return;
        }
        string path = LevelBuilder.Level3Path;
        if (!File.Exists(path) || File.ReadAllText(path).Contains("m_TagString: Player"))
        {
            return; // already built
        }
        // Asks to save your open scenes first, if they have changes. Cancel skips the build for now.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        LevelBuilder.BuildLevel3AndReturn();
    }
}
