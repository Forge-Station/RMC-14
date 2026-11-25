namespace Content.Shared._Forge.Special;

/// <summary>
///     Constants for the S.P.E.C.I.A.L. character stats system.
///     Based on Fallout 1-2 mechanics.
/// </summary>
/// <remarks>
///     Pattern: Atmospherics.cs (static class with public const)
///     Single source of truth for all SPECIAL-related bounds and defaults.
/// </remarks>
public static class CFSpecial
{
    /// <summary>
    ///     Minimum stat value (1 = Very Poor).
    /// </summary>
    public const int MinStatValue = 1;

    /// <summary>
    ///     Maximum stat value (10 = Heroic).
    /// </summary>
    public const int MaxStatValue = 10;

    /// <summary>
    ///     Default/baseline stat value (5 = Average, 100% modifiers).
    /// </summary>
    public const int DefaultStatValue = 5;

    /// <summary>
    ///     Number of stats in SPECIAL system (S.P.E.C.I.A.L. = 7).
    /// </summary>
    public const int StatCount = 7;

    /// <summary>
    ///     Default total points for character creation (7 stats × 5 default + 5 bonus).
    /// </summary>
    public const int DefaultTotalPoints = DefaultStatValue * StatCount + 5;
}
