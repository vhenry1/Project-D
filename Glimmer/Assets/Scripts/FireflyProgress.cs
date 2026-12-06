using System;
using UnityEngine;

// Which fireflies have been rescued and which levels are complete.
// Stored in the JSON save file through SaveSystem (it used to be PlayerPrefs).
public static class FireflyProgress
{
    public const int MaxFirefliesPerLevel = 3;

    /// <summary>Raised when a new firefly is rescued: (level scene name, fireflies found in that level).</summary>
    public static event Action<string, int> FireflyFound;

    /// <summary>Like GetFirefliesFound, but returns 0 for non-level scenes instead of throwing.</summary>
    public static int GetFirefliesFoundSafe(string sceneName)
    {
        return IsLevelScene(sceneName) ? GetFirefliesFound(sceneName) : 0;
    }

    public static bool IsLevelScene(string sceneName)
    {
        return sceneName == "Level1" || sceneName == "Level2" || sceneName == "Level3";
    }

    public static bool IsLevelCompleted(string levelSceneName)
    {
        LevelRecord record = SaveSystem.GetLevel(levelSceneName);
        return record != null && record.completed;
    }

    public static void MarkLevelCompleted(string levelSceneName)
    {
        ValidateLevelScene(levelSceneName);
        SaveSystem.GetLevel(levelSceneName, true).completed = true;
        SaveSystem.Save();
    }

    public static int GetFirefliesFound(string levelSceneName)
    {
        ValidateLevelScene(levelSceneName);
        string prefix = levelSceneName + "/";
        int found = SaveSystem.Data.rescuedFireflies.FindAll(id => id.StartsWith(prefix)).Count;
        return Mathf.Clamp(found, 0, MaxFirefliesPerLevel);
    }

    public static int RecordFireflyFound(string levelSceneName, string fireflyId)
    {
        ValidateLevelScene(levelSceneName);
        if (string.IsNullOrWhiteSpace(fireflyId))
        {
            throw new ArgumentException("A firefly ID is required.", nameof(fireflyId));
        }

        string key = levelSceneName + "/" + fireflyId;
        if (SaveSystem.Data.rescuedFireflies.Contains(key))
        {
            return GetFirefliesFound(levelSceneName);
        }

        SaveSystem.Data.rescuedFireflies.Add(key);
        SaveSystem.Save();
        int nowFound = GetFirefliesFound(levelSceneName);
        FireflyFound?.Invoke(levelSceneName, nowFound);
        return nowFound;
    }

    private static void ValidateLevelScene(string levelSceneName)
    {
        if (!IsLevelScene(levelSceneName))
        {
            throw new ArgumentException("Firefly progress requires a Level1, Level2, or Level3 scene name.", nameof(levelSceneName));
        }
    }
}
