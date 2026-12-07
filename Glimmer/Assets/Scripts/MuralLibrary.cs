using System;

// The story of the forest, told through nine hidden murals (three per level).
// Murals in the levels point at these by id; the gallery menu lists them all.
public class MuralInfo
{
    public readonly string Id;
    public readonly string Level;
    public readonly string Title;
    public readonly string Story;

    public MuralInfo(string id, string level, string title, string story)
    {
        Id = id;
        Level = level;
        Title = title;
        Story = story;
    }

    public bool IsFound => SaveSystem.Data.muralsFound.Contains(Id);
}

public static class MuralLibrary
{
    public static readonly MuralInfo[] All =
    {
        new MuralInfo("L1-M1", "Level1", "The Great Lantern Tree",
            "Long ago the Great Lantern Tree lit the whole forest, and every firefly was born from its glow."),
        new MuralInfo("L1-M2", "Level1", "The Swarm",
            "The fireflies carried its light to every flower and stone, and the forest was full of color."),
        new MuralInfo("L1-M3", "Level1", "The Night of Shadows",
            "One night the shadows crept in and the Lantern Tree went dark. The swarm scattered into the woods."),
        new MuralInfo("L2-M1", "Level2", "The Last Spark",
            "One small firefly kept glowing. Its light was faint, but the shadows could not put it out."),
        new MuralInfo("L2-M2", "Level2", "Waking the Forest",
            "Wherever the little light went, sleeping plants opened and the grey woods remembered their colors."),
        new MuralInfo("L2-M3", "Level2", "Home",
            "Together the swarm can light the Lantern Tree again, and bring the whole forest home."),
        new MuralInfo("L3-M1", "Level3", "The Tangled Roots",
            "High in the hills, the shadows had wrapped themselves around the Lantern Tree's roots and were drinking its last light."),
        new MuralInfo("L3-M2", "Level3", "Every Small Light",
            "No firefly could wake the tree alone, so each one gave a little of its glow to the next."),
        new MuralInfo("L3-M3", "Level3", "Dawn",
            "When the last firefly came home, the Lantern Tree blazed, the shadows melted into morning, and the forest woke for good."),
    };

    /// <summary>Raised the first time a mural is found.</summary>
    public static event Action<MuralInfo> Found;

    public static MuralInfo Find(string id) => Array.Find(All, m => m.Id == id);

    public static int CountFound(string level = null)
    {
        int count = 0;
        foreach (MuralInfo mural in All)
        {
            if ((level == null || mural.Level == level) && mural.IsFound) count++;
        }
        return count;
    }

    public static int CountInLevel(string level) => Array.FindAll(All, m => m.Level == level).Length;

    /// <summary>Saves the mural as found. Returns true if it's new.</summary>
    public static bool MarkFound(string id)
    {
        MuralInfo mural = Find(id);
        if (mural == null || mural.IsFound)
        {
            return false;
        }
        SaveSystem.Data.muralsFound.Add(id);
        SaveSystem.Save();
        Found?.Invoke(mural);
        return true;
    }
}
