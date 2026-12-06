using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Everything Glimmer remembers between play sessions, saved as one JSON file:
// level progress, rescued fireflies, murals found, pollen, upgrades, and settings.
// JsonUtility can't save dictionaries, so the data is kept in simple lists.

[Serializable]
public class LevelRecord
{
    public string level;
    public bool completed;
    public int bestStars;
    public int bestPollen;
}

[Serializable]
public class UpgradeRecord
{
    public string id;
    public int level;
}

/// <summary>One finished run, used by the local and global leaderboards.</summary>
[Serializable]
public class ScoreEntry
{
    public string level;      // "Level1"
    public string name;       // player name at the time
    public float time;        // seconds to clear the level (lower is better)
    public int stars;
    public int pollen;
    public Difficulty difficulty;
    public string date;       // "2026-12-06"
}

[Serializable]
public class SaveData
{
    public int version = 1;
    public List<LevelRecord> levels = new List<LevelRecord>();
    public List<string> rescuedFireflies = new List<string>(); // "Level1/Level1-Firefly-2"
    public List<string> muralsFound = new List<string>();
    public List<UpgradeRecord> upgrades = new List<UpgradeRecord>();
    public int pollen;

    // Leaderboards
    public string playerName = "";
    public List<ScoreEntry> localScores = new List<ScoreEntry>();
    public List<ScoreEntry> pendingGlobalScores = new List<ScoreEntry>(); // not uploaded yet (offline)

    // Settings
    public Difficulty difficulty = Difficulty.Normal;
    public float volume = 1f;
    public bool fullscreen = true;
    public int glowColor;
}

public static class SaveSystem
{
    private const string FileName = "glimmer_save.json";
    private static SaveData data;

    /// <summary>Where the save file lives (Application.persistentDataPath).</summary>
    public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    /// <summary>The loaded save. Loads from disk the first time it's used.</summary>
    public static SaveData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    /// <summary>Raised after every save (menus listen to refresh pollen counts etc.).</summary>
    public static event Action Saved;

    public static void Load()
    {
        data = null;
        try
        {
            if (File.Exists(FilePath))
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Couldn't read the save file, starting fresh: " + e.Message);
        }

        if (data == null) data = new SaveData();
        if (data.levels == null) data.levels = new List<LevelRecord>();
        if (data.rescuedFireflies == null) data.rescuedFireflies = new List<string>();
        if (data.muralsFound == null) data.muralsFound = new List<string>();
        if (data.upgrades == null) data.upgrades = new List<UpgradeRecord>();
        if (data.playerName == null) data.playerName = "";
        if (data.localScores == null) data.localScores = new List<ScoreEntry>();
        if (data.pendingGlobalScores == null) data.pendingGlobalScores = new List<ScoreEntry>();
    }

    public static void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning("Couldn't write the save file: " + e.Message);
        }
        Saved?.Invoke();
    }

    /// <summary>Wipes all progress but keeps settings.</summary>
    public static void ResetProgress()
    {
        SaveData fresh = new SaveData
        {
            difficulty = Data.difficulty,
            volume = Data.volume,
            fullscreen = Data.fullscreen,
            glowColor = Data.glowColor,
            playerName = Data.playerName
        };
        data = fresh;
        Save();
    }

    public static LevelRecord GetLevel(string level, bool create = false)
    {
        LevelRecord record = Data.levels.Find(l => l.level == level);
        if (record == null && create)
        {
            record = new LevelRecord { level = level };
            Data.levels.Add(record);
        }
        return record;
    }

    // ---------- settings ----------

    public static void SetVolume(float volume)
    {
        Data.volume = Mathf.Clamp01(volume);
        AudioListener.volume = Data.volume;
        Save();
    }

    public static void SetFullscreen(bool fullscreen)
    {
        Data.fullscreen = fullscreen;
        Screen.fullScreen = fullscreen;
        Save();
    }

    /// <summary>Applies saved settings as soon as the game starts.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySettingsOnStart()
    {
        AudioListener.volume = Data.volume;
#if !UNITY_EDITOR
        Screen.fullScreen = Data.fullscreen;
#endif
    }
}
