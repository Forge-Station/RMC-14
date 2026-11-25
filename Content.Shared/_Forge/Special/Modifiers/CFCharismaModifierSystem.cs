namespace Content.Shared._Forge.Special.Modifiers;

/// <summary>
///     Shared system for Charisma-based modifiers.
///     Provides reputation penalty reduction and squad leadership stats based on Charisma.
/// </summary>
/// <remarks>
///     Reputation Penalty Modifier (piecewise linear, centered on CH 5 = 100%):
///     - CH 1 = 200% penalty (×2.0) - Lowest Charisma means double the reputation loss
///     - CH 5 = 100% penalty (×1.0) - Average Charisma (baseline)
///     - CH 10 = 50% penalty (×0.5) - Highest Charisma means half the reputation loss
///
///     Squad Leadership Stats:
///     - Command Points: Max squad capacity (CH1=10, CH10=100)
///     - Cohesion Cost: Personal cost to join a squad (CH1=40, CH10=15)
/// </remarks>
public abstract class CFCharismaModifierSystem : EntitySystem
{
    [Dependency] protected readonly CFSharedSpecialSystem Special = default!;

    // Reputation penalty modifier values
    private const float MaxPenaltyMultiplier = 2.0f;       // CH 1 = 200% penalty
    private const float BaselinePenaltyMultiplier = 1.0f;  // CH 5 = 100% penalty (baseline)
    private const float MinPenaltyMultiplier = 0.5f;       // CH 10 = 50% penalty

    // Pre-calculated steps for piecewise linear interpolation (centered on baseline)
    // Below baseline (CH 1-5): (2.0 - 1.0) / (5 - 1) = 0.25 per point
    private const float BelowBaselineStep = (MaxPenaltyMultiplier - BaselinePenaltyMultiplier) / (CFSpecial.DefaultStatValue - CFSpecial.MinStatValue);
    // Above baseline (CH 5-10): (1.0 - 0.5) / (10 - 5) = 0.1 per point
    private const float AboveBaselineStep = (BaselinePenaltyMultiplier - MinPenaltyMultiplier) / (CFSpecial.MaxStatValue - CFSpecial.DefaultStatValue);

    /// <summary>
    ///     Gets the reputation penalty multiplier based on Charisma stat.
    ///     Lower values are better (less reputation lost on negative actions).
    /// </summary>
    /// <param name="charisma">Charisma stat value (1-10)</param>
    /// <returns>Multiplier from 0.5 (CH 10) to 2.0 (CH 1)</returns>
    public static float GetReputationPenaltyMultiplier(int charisma)
    {
        // Clamp to valid range
        charisma = Math.Clamp(charisma, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);

        // Piecewise linear interpolation centered on baseline (CH 5 = 100%)
        if (charisma < CFSpecial.DefaultStatValue)
            return BaselinePenaltyMultiplier + (CFSpecial.DefaultStatValue - charisma) * BelowBaselineStep;

        return BaselinePenaltyMultiplier - (charisma - CFSpecial.DefaultStatValue) * AboveBaselineStep;
    }

    /// <summary>
    ///     Gets reputation penalty multiplier as percentage string for UI display.
    ///     Shows the penalty multiplier (lower is better).
    /// </summary>
    public static string GetReputationPenaltyDisplay(int charisma)
    {
        var multiplier = GetReputationPenaltyMultiplier(charisma);
        return $"{multiplier * 100:F0}%";
    }

    #region Squad Leadership (Command & Cohesion)

    /// <summary>
    ///     Cohesion cost lookup table for each Charisma level (1-10).
    ///     CH1 = 40, CH10 = 15, linearly interpolated with integer values.
    /// </summary>
    private static readonly int[] CohesionCosts = { 40, 37, 34, 32, 29, 26, 23, 21, 18, 15 };

    /// <summary>
    ///     Gets the Command Points (max squad capacity) based on Charisma.
    ///     Higher Charisma allows leading larger squads.
    /// </summary>
    /// <param name="charisma">Charisma stat value (1-10)</param>
    /// <returns>Command points from 10 (CH 1) to 100 (CH 10)</returns>
    public static int GetCommandPoints(int charisma)
    {
        charisma = Math.Clamp(charisma, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);
        return charisma * 10;
    }

    /// <summary>
    ///     Gets the Cohesion Cost (personal squad cost) based on Charisma.
    ///     Higher Charisma means lower cost to join a squad.
    /// </summary>
    /// <param name="charisma">Charisma stat value (1-10)</param>
    /// <returns>Cohesion cost from 40 (CH 1) to 15 (CH 10)</returns>
    public static int GetCohesionCost(int charisma)
    {
        charisma = Math.Clamp(charisma, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);
        return CohesionCosts[charisma - 1];
    }

    /// <summary>
    ///     Gets Command Points as string for UI display.
    /// </summary>
    public static string GetCommandDisplay(int charisma) => GetCommandPoints(charisma).ToString();

    /// <summary>
    ///     Gets Command efficiency percentage based on Charisma.
    ///     CH5 = 100% (baseline), higher Charisma = higher command capability.
    /// </summary>
    /// <param name="charisma">Charisma stat value (1-10)</param>
    /// <returns>Efficiency from 20% (CH1) to 200% (CH10)</returns>
    /// <remarks>
    ///     Formula: Efficiency = (CommandPoints / BaselineCommand) × 100
    ///     Where BaselineCommand = 50 (CH5's command points)
    ///
    ///     Values: CH1=20%, CH2=40%, CH3=60%, CH4=80%, CH5=100%,
    ///             CH6=120%, CH7=140%, CH8=160%, CH9=180%, CH10=200%
    /// </remarks>
    public static int GetCommandEfficiency(int charisma)
    {
        var commandPoints = GetCommandPoints(charisma);
        const int baselineCommand = 50; // CH5's command points
        return commandPoints * 100 / baselineCommand;
    }

    /// <summary>
    ///     Gets Command efficiency as percentage string for UI display.
    /// </summary>
    public static string GetCommandEfficiencyDisplay(int charisma) => $"{GetCommandEfficiency(charisma)}%";

    /// <summary>
    ///     Gets Cohesion Cost as string for UI display.
    /// </summary>
    public static string GetCohesionDisplay(int charisma) => GetCohesionCost(charisma).ToString();

    /// <summary>
    ///     Gets Squad Efficiency percentage based on Charisma.
    ///     CH5 = 100% (baseline), higher Charisma = higher efficiency.
    ///     This is an inverted display of Cohesion for better UX (higher = better).
    /// </summary>
    /// <param name="charisma">Charisma stat value (1-10)</param>
    /// <returns>Efficiency from 73% (CH1) to 193% (CH10)</returns>
    /// <remarks>
    ///     Formula: Efficiency = (BaselineCost / ActualCost) × 100
    ///     Where BaselineCost = 29 (CH5's cohesion cost)
    ///
    ///     Values: CH1=73%, CH2=78%, CH3=85%, CH4=91%, CH5=100%,
    ///             CH6=112%, CH7=126%, CH8=138%, CH9=161%, CH10=193%
    /// </remarks>
    public static int GetSquadEfficiency(int charisma)
    {
        var cohesionCost = GetCohesionCost(charisma);
        const int baselineCost = 29; // CH5's cohesion cost
        return (int)Math.Round(baselineCost * 100.0 / cohesionCost);
    }

    /// <summary>
    ///     Gets Squad Efficiency as percentage string for UI display.
    /// </summary>
    public static string GetSquadEfficiencyDisplay(int charisma) => $"{GetSquadEfficiency(charisma)}%";

    #endregion
}
