using UnityEngine;

public enum Difficulty { Easy, Normal, Hard }

// Player-chosen settings that change gameplay: difficulty and glow color.
// Stored in the save file (SaveSystem), read by LevelManager when a level starts.
public static class GameSettings
{
    public static Difficulty Difficulty
    {
        get => SaveSystem.Data.difficulty;
        set
        {
            SaveSystem.Data.difficulty = value;
            SaveSystem.Save();
        }
    }

    /// <summary>How fast glow drains over time.</summary>
    public static float DrainMultiplier
    {
        get
        {
            switch (Difficulty)
            {
                case Difficulty.Easy: return 0.6f;
                case Difficulty.Hard: return 1.5f;
                default: return 1f;
            }
        }
    }

    /// <summary>How much glow shadows and falls take away.</summary>
    public static float DamageMultiplier
    {
        get
        {
            switch (Difficulty)
            {
                case Difficulty.Easy: return 0.6f;
                case Difficulty.Hard: return 1.4f;
                default: return 1f;
            }
        }
    }

    public static string Describe(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Easy: return "Glow drains slowly and shadows hit softly.";
            case Difficulty.Hard: return "Glow drains fast and shadows hit hard.";
            default: return "The way the forest was meant to be played.";
        }
    }

    // ---------- glow color ----------

    public static readonly string[] GlowColorNames = { "WARM GOLD", "MOONLIGHT", "ROSE", "MINT" };

    public static readonly Color[] GlowColors =
    {
        new Color(0.909f, 0.748f, 0.417f),
        new Color(0.62f, 0.78f, 1f),
        new Color(1f, 0.6f, 0.75f),
        new Color(0.6f, 1f, 0.78f)
    };

    public static int GlowColorIndex
    {
        get => Mathf.Clamp(SaveSystem.Data.glowColor, 0, GlowColors.Length - 1);
        set
        {
            SaveSystem.Data.glowColor = Mathf.Clamp(value, 0, GlowColors.Length - 1);
            SaveSystem.Save();
        }
    }

    public static Color GlowColor => GlowColors[GlowColorIndex];
}
