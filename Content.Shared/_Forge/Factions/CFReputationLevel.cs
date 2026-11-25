using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Factions;

/// <summary>
///     Fallout-style reputation levels from -100 to +100.
///     Follows the classic 11-tier system from Fallout: New Vegas.
/// </summary>
[Serializable, NetSerializable]
public enum CFReputationLevel : byte
{
    Vilified = 0,   // -100 to -81
    Hated = 1,      // -80 to -61
    Shunned = 2,    // -60 to -41
    Unpopular = 3,  // -40 to -21
    MixedRep = 4,   // -20 to -1
    Neutral = 5,    // 0 to 19
    Accepted = 6,   // 20 to 39
    Liked = 7,      // 40 to 59
    Idolized = 8,   // 60 to 79
    Revered = 9,    // 80 to 99
    Legendary = 10  // 100
}

/// <summary>
///     Extension methods for CFReputationLevel providing localization keys and value mapping.
/// </summary>
public static class CFReputationLevelExtensions
{
    // Pre-computed localization keys to avoid string allocations
    private static readonly string[] LocKeys =
    [
        "cf-reputation-level-vilified",
        "cf-reputation-level-hated",
        "cf-reputation-level-shunned",
        "cf-reputation-level-unpopular",
        "cf-reputation-level-mixedrep",
        "cf-reputation-level-neutral",
        "cf-reputation-level-accepted",
        "cf-reputation-level-liked",
        "cf-reputation-level-idolized",
        "cf-reputation-level-revered",
        "cf-reputation-level-legendary"
    ];

    private static readonly string[] DescLocKeys =
    [
        "cf-reputation-level-vilified-desc",
        "cf-reputation-level-hated-desc",
        "cf-reputation-level-shunned-desc",
        "cf-reputation-level-unpopular-desc",
        "cf-reputation-level-mixedrep-desc",
        "cf-reputation-level-neutral-desc",
        "cf-reputation-level-accepted-desc",
        "cf-reputation-level-liked-desc",
        "cf-reputation-level-idolized-desc",
        "cf-reputation-level-revered-desc",
        "cf-reputation-level-legendary-desc"
    ];

    // Pre-computed array for GetAllLevels
    private static readonly CFReputationLevel[] AllLevels =
    [
        CFReputationLevel.Vilified,
        CFReputationLevel.Hated,
        CFReputationLevel.Shunned,
        CFReputationLevel.Unpopular,
        CFReputationLevel.MixedRep,
        CFReputationLevel.Neutral,
        CFReputationLevel.Accepted,
        CFReputationLevel.Liked,
        CFReputationLevel.Idolized,
        CFReputationLevel.Revered,
        CFReputationLevel.Legendary
    ];

    /// <summary>
    ///     Converts a reputation value (-100 to +100) to a reputation level.
    /// </summary>
    public static CFReputationLevel GetLevelFromValue(int reputation)
    {
        return reputation switch
        {
            <= -81 => CFReputationLevel.Vilified,
            <= -61 => CFReputationLevel.Hated,
            <= -41 => CFReputationLevel.Shunned,
            <= -21 => CFReputationLevel.Unpopular,
            <= -1 => CFReputationLevel.MixedRep,
            <= 19 => CFReputationLevel.Neutral,
            <= 39 => CFReputationLevel.Accepted,
            <= 59 => CFReputationLevel.Liked,
            <= 79 => CFReputationLevel.Idolized,
            <= 99 => CFReputationLevel.Revered,
            _ => CFReputationLevel.Legendary
        };
    }

    /// <summary>
    ///     Gets the localization key for the level name.
    ///     Example: "cf-reputation-level-vilified"
    /// </summary>
    public static string GetLocKey(this CFReputationLevel level)
    {
        return LocKeys[(int)level];
    }

    /// <summary>
    ///     Gets the localization key for the level description.
    ///     Example: "cf-reputation-level-vilified-desc"
    /// </summary>
    public static string GetDescLocKey(this CFReputationLevel level)
    {
        return DescLocKeys[(int)level];
    }

    /// <summary>
    ///     Gets the minimum reputation value for this level.
    /// </summary>
    public static int GetMinValue(this CFReputationLevel level)
    {
        return level switch
        {
            CFReputationLevel.Vilified => -100,
            CFReputationLevel.Hated => -80,
            CFReputationLevel.Shunned => -60,
            CFReputationLevel.Unpopular => -40,
            CFReputationLevel.MixedRep => -20,
            CFReputationLevel.Neutral => 0,
            CFReputationLevel.Accepted => 20,
            CFReputationLevel.Liked => 40,
            CFReputationLevel.Idolized => 60,
            CFReputationLevel.Revered => 80,
            CFReputationLevel.Legendary => 100,
            _ => 0
        };
    }

    /// <summary>
    ///     Gets the maximum reputation value for this level.
    /// </summary>
    public static int GetMaxValue(this CFReputationLevel level)
    {
        return level switch
        {
            CFReputationLevel.Vilified => -81,
            CFReputationLevel.Hated => -61,
            CFReputationLevel.Shunned => -41,
            CFReputationLevel.Unpopular => -21,
            CFReputationLevel.MixedRep => -1,
            CFReputationLevel.Neutral => 19,
            CFReputationLevel.Accepted => 39,
            CFReputationLevel.Liked => 59,
            CFReputationLevel.Idolized => 79,
            CFReputationLevel.Revered => 99,
            CFReputationLevel.Legendary => 100,
            _ => 0
        };
    }

    /// <summary>
    ///     Gets all reputation levels in order from worst to best.
    ///     Returns pre-computed array to avoid allocations.
    /// </summary>
    public static IReadOnlyList<CFReputationLevel> GetAllLevels()
    {
        return AllLevels;
    }
}
