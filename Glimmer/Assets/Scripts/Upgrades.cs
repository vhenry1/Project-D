using UnityEngine;

// The upgrade shop's upgrades. Bought with pollen (collected in levels),
// saved in the save file, and applied to the player when a level starts.
public class UpgradeDefinition
{
    public readonly string Id;
    public readonly string Name;
    public readonly string Description;
    public readonly int[] Costs; // cost of each level, so Costs.Length = max level

    public UpgradeDefinition(string id, string name, string description, int[] costs)
    {
        Id = id;
        Name = name;
        Description = description;
        Costs = costs;
    }

    public int MaxLevel => Costs.Length;
    public int Level => Upgrades.GetLevel(Id);
    public bool IsMaxed => Level >= MaxLevel;
    public int NextCost => IsMaxed ? 0 : Costs[Level];
}

public static class Upgrades
{
    public const float GlowPerLevel = 20f;
    public const float PulseRadiusPerLevel = 0.75f;
    public const float HoverPerLevel = 0.4f;
    public const float DrainReductionPerLevel = 0.15f;

    public static readonly UpgradeDefinition BrighterHeart = new UpgradeDefinition(
        "glow", "BRIGHTER HEART", "+20 max glow", new[] { 8, 16, 28 });
    public static readonly UpgradeDefinition WiderPulse = new UpgradeDefinition(
        "pulse", "WIDER PULSE", "Light pulse reaches further", new[] { 8, 16, 28 });
    public static readonly UpgradeDefinition LongerHover = new UpgradeDefinition(
        "hover", "LIGHTER WINGS", "Hover for longer", new[] { 6, 12, 20 });
    public static readonly UpgradeDefinition SteadyLight = new UpgradeDefinition(
        "drain", "STEADY LIGHT", "Glow drains 15% slower", new[] { 10, 20, 30 });

    public static readonly UpgradeDefinition[] All = { BrighterHeart, WiderPulse, LongerHover, SteadyLight };

    public static int Pollen => SaveSystem.Data.pollen;

    public static int GetLevel(string id)
    {
        UpgradeRecord record = SaveSystem.Data.upgrades.Find(u => u.id == id);
        return record != null ? record.level : 0;
    }

    public static bool CanBuy(UpgradeDefinition upgrade) => !upgrade.IsMaxed && Pollen >= upgrade.NextCost;

    public static bool TryBuy(UpgradeDefinition upgrade)
    {
        if (!CanBuy(upgrade))
        {
            return false;
        }
        SaveSystem.Data.pollen -= upgrade.NextCost;
        UpgradeRecord record = SaveSystem.Data.upgrades.Find(u => u.id == upgrade.Id);
        if (record == null)
        {
            record = new UpgradeRecord { id = upgrade.Id };
            SaveSystem.Data.upgrades.Add(record);
        }
        record.level++;
        SaveSystem.Save();
        return true;
    }

    /// <summary>Applies every bought upgrade to the player at the start of a level.</summary>
    public static void ApplyTo(PlayerController player, GlowMeter glow, LightPulse pulse)
    {
        if (glow != null)
        {
            glow.MaxGlow += GlowPerLevel * BrighterHeart.Level;
            glow.DrainPerSecond *= 1f - DrainReductionPerLevel * SteadyLight.Level;
            glow.ResetGlow(); // start the level full with the new max
        }
        if (pulse != null)
        {
            pulse.Radius += PulseRadiusPerLevel * WiderPulse.Level;
        }
        if (player != null)
        {
            player.HoverDuration += HoverPerLevel * LongerHover.Level;
        }
    }
}
