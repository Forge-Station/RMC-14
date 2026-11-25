using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Special;

/// <summary>
///     Represents the 7 S.P.E.C.I.A.L. character statistics from Fallout.
///     Using enum instead of prototypes because this is a fixed set that will never change.
/// </summary>
[Serializable, NetSerializable]
public enum CFSpecialStatType : byte
{
    Strength = 0,
    Perception = 1,
    Endurance = 2,
    Charisma = 3,
    Intelligence = 4,
    Agility = 5,
    Luck = 6
}

/// <summary>
///     Extension methods for CFSpecialStatType providing localization keys and display helpers.
/// </summary>
public static class CFSpecialStatExtensions
{
    /// <summary>
    ///     Gets the short 2-letter abbreviation (ST, PE, EN, CH, IN, AG, LK).
    /// </summary>
    public static string GetShortName(this CFSpecialStatType stat)
    {
        return stat switch
        {
            CFSpecialStatType.Strength => "ST",
            CFSpecialStatType.Perception => "PE",
            CFSpecialStatType.Endurance => "EN",
            CFSpecialStatType.Charisma => "CH",
            CFSpecialStatType.Intelligence => "IN",
            CFSpecialStatType.Agility => "AG",
            CFSpecialStatType.Luck => "LK",
            _ => "??"
        };
    }

    /// <summary>
    ///     Gets the localization key for the stat name.
    ///     Example: "cf-special-stat-strength"
    /// </summary>
    public static string GetNameLocKey(this CFSpecialStatType stat)
    {
        return $"cf-special-stat-{stat.ToString().ToLowerInvariant()}";
    }

    /// <summary>
    ///     Gets the localization key for the stat description.
    ///     Example: "cf-special-stat-strength-desc"
    /// </summary>
    public static string GetDescLocKey(this CFSpecialStatType stat)
    {
        return $"cf-special-stat-{stat.ToString().ToLowerInvariant()}-desc";
    }

    /// <summary>
    ///     Gets a text descriptor based on stat value (like Fallout 2).
    ///     1 = Very Poor, 5 = Average, 10 = Heroic
    /// </summary>
    public static string GetValueDescriptor(this CFSpecialStatType stat, int value)
    {
        return value switch
        {
            1 => "cf-special-descriptor-verypoor",
            2 => "cf-special-descriptor-poor",
            3 => "cf-special-descriptor-belowavg",
            4 => "cf-special-descriptor-fair",
            5 => "cf-special-descriptor-average",
            6 => "cf-special-descriptor-good",
            7 => "cf-special-descriptor-great",
            8 => "cf-special-descriptor-excellent",
            9 => "cf-special-descriptor-superior",
            10 => "cf-special-descriptor-heroic",
            _ => "cf-special-descriptor-average"
        };
    }

    /// <summary>
    ///     Gets all stat types in display order.
    /// </summary>
    public static CFSpecialStatType[] GetAllStats()
    {
        return new[]
        {
            CFSpecialStatType.Strength,
            CFSpecialStatType.Perception,
            CFSpecialStatType.Endurance,
            CFSpecialStatType.Charisma,
            CFSpecialStatType.Intelligence,
            CFSpecialStatType.Agility,
            CFSpecialStatType.Luck
        };
    }
}
