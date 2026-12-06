using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Exceptions;
using Unity.Services.Leaderboards.Models;
using UnityEngine;

// Leaderboards rank each level by clear time (fastest first).
//
// Local:  the best 10 runs per level on this computer, kept in the save file.
// Global: Unity Gaming Services Leaderboards, one board per level ("glimmer_level1", ...).
//         Players sign in anonymously; if the game is offline or the boards aren't deployed
//         yet, scores wait in the save file and upload the next time a connection works.

/// <summary>One row on a leaderboard screen.</summary>
public class LeaderboardRow
{
    public int Rank;          // 1-based
    public string Name;
    public float Time;
    public int Stars;
    public string Difficulty;
    public bool IsMe;
}

public static class Leaderboards
{
    public const int LocalSize = 10;
    public const string DefaultName = "Firefly";

    /// <summary>The player's chosen name (letters, numbers, - and _ only).</summary>
    public static string PlayerName
    {
        get => string.IsNullOrEmpty(SaveSystem.Data.playerName) ? DefaultName : SaveSystem.Data.playerName;
        set
        {
            string clean = CleanName(value);
            if (clean == SaveSystem.Data.playerName) return;
            SaveSystem.Data.playerName = clean;
            SaveSystem.Save();
            GlobalLeaderboard.SyncNameInBackground();
        }
    }

    public static string CleanName(string name)
    {
        StringBuilder builder = new StringBuilder();
        foreach (char c in name ?? "")
        {
            if (char.IsLetterOrDigit(c) || c == '-' || c == '_') builder.Append(c);
            if (builder.Length >= 20) break;
        }
        return builder.ToString();
    }

    public static string FormatTime(float seconds)
    {
        int minutes = Mathf.FloorToInt(seconds / 60f);
        float rest = seconds - minutes * 60f;
        return minutes + ":" + rest.ToString("00.00");
    }

    /// <summary>
    /// Records a finished run on both boards. Returns the run's place on the local board
    /// (1-based), or 0 if it didn't make the top 10.
    /// </summary>
    public static int Submit(string level, float time, int stars, int pollen)
    {
        ScoreEntry entry = new ScoreEntry
        {
            level = level,
            name = PlayerName,
            time = Mathf.Round(time * 100f) / 100f,
            stars = stars,
            pollen = pollen,
            difficulty = GameSettings.Difficulty,
            date = DateTime.Now.ToString("yyyy-MM-dd")
        };
        int place = LocalLeaderboard.Add(entry);
        SaveSystem.Data.pendingGlobalScores.Add(entry);
        SaveSystem.Save();
        GlobalLeaderboard.UploadPendingInBackground();
        return place;
    }
}

public static class LocalLeaderboard
{
    /// <summary>Best runs for a level, fastest first.</summary>
    public static List<ScoreEntry> Top(string level)
    {
        List<ScoreEntry> list = SaveSystem.Data.localScores.FindAll(e => e.level == level);
        list.Sort((a, b) => a.time.CompareTo(b.time));
        return list;
    }

    public static float? BestTime(string level)
    {
        List<ScoreEntry> top = Top(level);
        return top.Count > 0 ? top[0].time : (float?)null;
    }

    /// <summary>Adds the run, trims the level to the top 10, and returns its place (0 = didn't make it).
    /// The caller saves.</summary>
    public static int Add(ScoreEntry entry)
    {
        SaveSystem.Data.localScores.Add(entry);
        List<ScoreEntry> top = Top(entry.level);
        for (int i = Leaderboards.LocalSize; i < top.Count; i++)
        {
            SaveSystem.Data.localScores.Remove(top[i]);
        }
        int index = top.IndexOf(entry);
        return index >= 0 && index < Leaderboards.LocalSize ? index + 1 : 0;
    }

    public static List<LeaderboardRow> Rows(string level)
    {
        List<LeaderboardRow> rows = new List<LeaderboardRow>();
        List<ScoreEntry> top = Top(level);
        for (int i = 0; i < top.Count; i++)
        {
            rows.Add(new LeaderboardRow
            {
                Rank = i + 1,
                Name = top[i].name,
                Time = top[i].time,
                Stars = top[i].stars,
                Difficulty = top[i].difficulty.ToString(),
                IsMe = false
            });
        }
        return rows;
    }
}

public static class GlobalLeaderboard
{
    // Extra info stored with each global score (shown on the board).
    [Serializable]
    private class ScoreMetadata
    {
        public int stars;
        public int pollen;
        public string difficulty;
    }

    private static Task<bool> connecting;
    private static bool uploading;

    public static bool IsConnected =>
        UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn;

    /// <summary>A short message for the UI when the last connection or request failed.</summary>
    public static string LastError { get; private set; }

    public static string LeaderboardId(string level) => "glimmer_" + level.ToLowerInvariant();

    /// <summary>Starts Unity Services and signs in anonymously (once). Safe to call often.</summary>
    public static Task<bool> ConnectAsync()
    {
        if (IsConnected) return Task.FromResult(true);
        // Reuse a connection attempt that's still running; retry one that failed.
        if (connecting == null || (connecting.IsCompleted && !connecting.Result))
        {
            connecting = Connect();
        }
        return connecting;
    }

    private static async Task<bool> Connect()
    {
        try
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                await UnityServices.InitializeAsync();
            }
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            LastError = null;
            await SyncName();
            return true;
        }
        catch (Exception e)
        {
            LastError = "Offline: couldn't reach the leaderboard server.";
            Debug.LogWarning("Global leaderboard connection failed: " + e.Message);
            return false;
        }
    }

    /// <summary>Global names come back as "Name#1234"; this drops the number.</summary>
    public static string DisplayName(string playerName)
    {
        if (string.IsNullOrEmpty(playerName)) return Leaderboards.DefaultName;
        int hash = playerName.LastIndexOf('#');
        return hash > 0 ? playerName.Substring(0, hash) : playerName;
    }

    public static async void SyncNameInBackground()
    {
        if (await ConnectAsync()) await SyncName();
    }

    private static async Task SyncName()
    {
        string wanted = Leaderboards.PlayerName;
        if (DisplayName(AuthenticationService.Instance.PlayerName) == wanted) return;
        try
        {
            await AuthenticationService.Instance.UpdatePlayerNameAsync(wanted);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Couldn't update the global player name: " + e.Message);
        }
    }

    public static async void UploadPendingInBackground() => await UploadPendingAsync();

    /// <summary>Uploads every score that's waiting in the save file.</summary>
    public static async Task UploadPendingAsync()
    {
        if (uploading || SaveSystem.Data.pendingGlobalScores.Count == 0) return;
        uploading = true;
        try
        {
            if (!await ConnectAsync()) return;
            List<ScoreEntry> pending = new List<ScoreEntry>(SaveSystem.Data.pendingGlobalScores);
            foreach (ScoreEntry entry in pending)
            {
                try
                {
                    ScoreMetadata metadata = new ScoreMetadata
                    {
                        stars = entry.stars,
                        pollen = entry.pollen,
                        difficulty = entry.difficulty.ToString()
                    };
                    await LeaderboardsService.Instance.AddPlayerScoreAsync(LeaderboardId(entry.level), entry.time,
                        new AddPlayerScoreOptions { Metadata = metadata });
                    SaveSystem.Data.pendingGlobalScores.Remove(entry);
                }
                catch (LeaderboardsException e) when (e.Reason == LeaderboardsExceptionReason.LeaderboardNotFound)
                {
                    LastError = "The global board for " + entry.level + " isn't set up yet.";
                    Debug.LogWarning("Leaderboard " + LeaderboardId(entry.level) + " doesn't exist. Deploy Assets/Leaderboards.");
                }
                catch (Exception e)
                {
                    LastError = "Couldn't upload a score. It will retry later.";
                    Debug.LogWarning("Score upload failed: " + e.Message);
                    break; // probably offline; keep the rest for later
                }
            }
            SaveSystem.Save();
        }
        finally
        {
            uploading = false;
        }
    }

    /// <summary>Top scores for a level, plus the player's own row if they're outside the top.
    /// Returns null if the board couldn't be loaded (see LastError).</summary>
    public static async Task<List<LeaderboardRow>> GetRowsAsync(string level, int limit = 10)
    {
        if (!await ConnectAsync()) return null;
        await UploadPendingAsync();

        string id = LeaderboardId(level);
        string myId = AuthenticationService.Instance.PlayerId;
        List<LeaderboardRow> rows = new List<LeaderboardRow>();
        try
        {
            LeaderboardScoresPage page = await LeaderboardsService.Instance.GetScoresAsync(id,
                new GetScoresOptions { Limit = limit, IncludeMetadata = true });
            bool meShown = false;
            foreach (LeaderboardEntry entry in page.Results)
            {
                LeaderboardRow row = ToRow(entry, myId);
                meShown |= row.IsMe;
                rows.Add(row);
            }

            if (!meShown)
            {
                try
                {
                    LeaderboardEntry mine = await LeaderboardsService.Instance.GetPlayerScoreAsync(id,
                        new GetPlayerScoreOptions { IncludeMetadata = true });
                    rows.Add(ToRow(mine, myId));
                }
                catch (LeaderboardsException e) when (e.Reason == LeaderboardsExceptionReason.EntryNotFound)
                {
                    // No score on this board yet.
                }
            }
            LastError = null;
            return rows;
        }
        catch (LeaderboardsException e) when (e.Reason == LeaderboardsExceptionReason.LeaderboardNotFound)
        {
            LastError = "The global board for this level isn't set up yet.";
            return null;
        }
        catch (Exception e)
        {
            LastError = "Couldn't load the global board.";
            Debug.LogWarning("Loading leaderboard " + id + " failed: " + e.Message);
            return null;
        }
    }

    private static LeaderboardRow ToRow(LeaderboardEntry entry, string myId)
    {
        ScoreMetadata metadata = null;
        if (!string.IsNullOrEmpty(entry.Metadata))
        {
            try { metadata = JsonUtility.FromJson<ScoreMetadata>(entry.Metadata); }
            catch (Exception) { metadata = null; }
        }
        return new LeaderboardRow
        {
            Rank = entry.Rank + 1, // the service counts from 0
            Name = DisplayName(entry.PlayerName),
            Time = (float)entry.Score,
            Stars = metadata != null ? metadata.stars : 0,
            Difficulty = metadata != null ? metadata.difficulty : "",
            IsMe = entry.PlayerId == myId
        };
    }
}
