using System;
using UnityEngine;

public static class FireflyProgress
{
    public const int MaxFirefliesPerLevel = 3;

    private const string ProgressKeyPrefix = "Glimmer.FirefliesFound.";
    private const string CollectedKeyPrefix = "Glimmer.FireflyCollected.";
    private const string CompletedKeyPrefix = "Glimmer.LevelCompleted.";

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
        return PlayerPrefs.GetInt(CompletedKeyPrefix + levelSceneName, 0) == 1;
    }

    public static void MarkLevelCompleted(string levelSceneName)
    {
        ValidateLevelScene(levelSceneName);
        PlayerPrefs.SetInt(CompletedKeyPrefix + levelSceneName, 1);
        PlayerPrefs.Save();
    }

    public static int GetFirefliesFound(string levelSceneName)
    {
        ValidateLevelScene(levelSceneName);
        return Mathf.Clamp(PlayerPrefs.GetInt(ProgressKeyPrefix + levelSceneName, 0), 0, MaxFirefliesPerLevel);
    }

    public static int RecordFireflyFound(string levelSceneName, string fireflyId)
    {
        ValidateLevelScene(levelSceneName);
        if (string.IsNullOrWhiteSpace(fireflyId))
        {
            throw new ArgumentException("A firefly ID is required.", nameof(fireflyId));
        }

        string collectedKey = CollectedKeyPrefix + levelSceneName + "." + fireflyId;
        if (PlayerPrefs.GetInt(collectedKey, 0) == 1)
        {
            return GetFirefliesFound(levelSceneName);
        }

        int found = GetFirefliesFound(levelSceneName);
        if (found < MaxFirefliesPerLevel)
        {
            PlayerPrefs.SetInt(ProgressKeyPrefix + levelSceneName, found + 1);
        }
        PlayerPrefs.SetInt(collectedKey, 1);
        PlayerPrefs.Save();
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
