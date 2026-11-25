namespace Content.Shared._Forge.Special.Modifiers;

/// <summary>
///     Shared system for Luck-based modifiers.
///     Luck affects random chance outcomes - higher luck reduces bad outcomes.
/// </summary>
/// <remarks>
///     Formulas use piecewise linear interpolation centered on DefaultStatValue (5 = 100%):
///     - Chance Multiplier: 150% (LK 1) → 100% (LK 5) → 50% (LK 10)
///
///     Note: This is an INVERSE multiplier - applied to BAD chances (fail, break).
///     Higher luck = lower multiplier = lower chance of bad outcomes.
///
///     Example: Base 20% break chance × LK 10 (50%) = 10% effective break chance
/// </remarks>
public abstract class CFLuckModifierSystem : EntitySystem
{
    [Dependency] protected readonly CFSharedSpecialSystem Special = default!;

    // Baseline multiplier at DefaultStatValue (LK 5)
    private const float BaselineMultiplier = 1.0f;

    // Chance multiplier range (INVERSE): 150% (LK 1) → 100% (LK 5) → 50% (LK 10)
    // High luck REDUCES bad chances, so we use this as a multiplier on bad outcomes
    private const float ChanceMaxMultiplier = 1.5f; // Bad luck = higher chance of bad things
    private const float ChanceMinMultiplier = 0.5f; // Good luck = lower chance of bad things

    // Pre-calculated steps (centered on baseline)
    // Below baseline (LK 1-5): (1.5 - 1.0) / (5 - 1) = 0.125 per point
    // Above baseline (LK 5-10): (1.0 - 0.5) / (10 - 5) = 0.1 per point
    private const float BelowBaselineStep = (ChanceMaxMultiplier - BaselineMultiplier) / (CFSpecial.DefaultStatValue - CFSpecial.MinStatValue);
    private const float AboveBaselineStep = (BaselineMultiplier - ChanceMinMultiplier) / (CFSpecial.MaxStatValue - CFSpecial.DefaultStatValue);

    public override void Initialize()
    {
        base.Initialize();

        // Luck modifiers are applied directly via static methods, no events needed currently
        // Future: Could subscribe to gambling events, critical hit events, etc.
    }

    #region Static Multiplier Methods

    /// <summary>
    ///     Calculates the chance multiplier based on Luck.
    ///     This is an INVERSE multiplier - applied to BAD outcomes (break, fail).
    ///     Uses piecewise linear interpolation: 150% (LK 1) → 100% (LK 5) → 50% (LK 10)
    /// </summary>
    /// <param name="luck">Luck stat value (1-10)</param>
    /// <returns>Multiplier to apply to bad chance values</returns>
    public static float GetChanceMultiplier(int luck)
    {
        luck = Math.Clamp(luck, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);

        // Piecewise linear: different slopes below and above baseline (LK 5)
        if (luck <= CFSpecial.DefaultStatValue)
        {
            // Below baseline: higher luck = lower multiplier (going from 1.5 down to 1.0)
            return ChanceMaxMultiplier - (luck - CFSpecial.MinStatValue) * BelowBaselineStep;
        }
        else
        {
            // Above baseline: higher luck = lower multiplier (going from 1.0 down to 0.5)
            return BaselineMultiplier - (luck - CFSpecial.DefaultStatValue) * AboveBaselineStep;
        }
    }

    /// <summary>
    ///     Applies luck modifier to a base chance value.
    ///     Higher luck reduces the effective chance.
    /// </summary>
    /// <param name="baseChance">Base chance (0.0 - 1.0)</param>
    /// <param name="luck">Luck stat value (1-10)</param>
    /// <returns>Modified chance value</returns>
    public static float ApplyLuckToChance(float baseChance, int luck)
    {
        return Math.Clamp(baseChance * GetChanceMultiplier(luck), 0f, 1f);
    }

    #endregion

    #region Display Methods

    /// <summary>
    ///     Gets the chance multiplier as a percentage string for UI display.
    ///     Note: Lower is better (less chance of bad outcomes).
    /// </summary>
    public static string GetChanceMultiplierDisplay(int luck)
    {
        var multiplier = GetChanceMultiplier(luck);
        return $"{multiplier * 100:F0}%";
    }

    /// <summary>
    ///     Gets lockpick success display for UI.
    ///     Shows what percentage of base success chance is achieved.
    ///     Note: This inverts the logic - higher luck = higher displayed success.
    /// </summary>
    public static string GetLockpickSuccessDisplay(int luck)
    {
        // Invert the multiplier for display purposes
        // LK 1 (150% bad chance) → 66% success display
        // LK 5 (100% bad chance) → 100% success display
        // LK 10 (50% bad chance) → 150% success display
        var multiplier = GetChanceMultiplier(luck);
        var successMultiplier = 1f / multiplier; // Invert for "good" display
        return $"{successMultiplier * 100:F0}%";
    }

    /// <summary>
    ///     Gets lockpick survival display for UI.
    ///     Shows how much lower the break chance is.
    /// </summary>
    public static string GetLockpickSurvivalDisplay(int luck)
    {
        var multiplier = GetChanceMultiplier(luck);
        // Lower multiplier = better survival
        // LK 1 = 50% survival modifier (bad)
        // LK 5 = 100% survival modifier (baseline)
        // LK 10 = 200% survival modifier (good)
        var survivalModifier = 1f / multiplier;
        return $"{survivalModifier * 100:F0}%";
    }

    /// <summary>
    ///     Calculates item survival rate when locked container is destroyed.
    ///     Linear: Luck 1 = 50%, Luck 10 = 100%
    /// </summary>
    public static float GetItemSurvivalRate(int luck)
    {
        luck = Math.Clamp(luck, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);
        // 50% base + 50% over 9 luck points = ~5.56% per point
        return 0.5f + (luck - 1) * (0.5f / 9f);
    }

    /// <summary>
    ///     Gets item survival rate display for UI.
    ///     Shows chance for items to survive when a locked container is smashed.
    /// </summary>
    public static string GetItemSurvivalDisplay(int luck)
    {
        var rate = GetItemSurvivalRate(luck);
        return $"{rate * 100:F0}%";
    }

    #endregion
}
