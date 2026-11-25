using Content.Shared._RMC14.Evasion;

namespace Content.Shared._Forge.Special.Modifiers;

/// <summary>
///     Shared system for Agility and Luck-based evasion modifiers.
///     Adds evasion bonus/penalty based on S.P.E.C.I.A.L. stats.
/// </summary>
/// <remarks>
///     Formulas use piecewise linear interpolation centered on DefaultStatValue (5 = 0 bonus):
///
///     Agility (primary evasion stat - dominates):
///       AG 1-4:  -8 to -2 (-2 per point below 5)
///       AG 5:    0 (baseline)
///       AG 6-10: +2.4 to +12 (+2.4 per point above 5)
///
///     Luck (secondary evasion stat):
///       LK 1-4:  -4 to -1 (-1 per point below 5)
///       LK 5:    0 (baseline)
///       LK 6-10: +1.6 to +8 (+1.6 per point above 5)
///
///     Combined ranges:
///       - Maximum (AG 10 + LK 10): +20 evasion
///       - Baseline (AG 5 + LK 5): 0 evasion
///       - Minimum (AG 1 + LK 1): -12 evasion
///
///     Effect on combat:
///       - Positive evasion reduces enemy hit chance (accuracy -= evasion)
///       - Negative evasion INCREASES enemy hit chance (easier to hit)
///       - Example: 90 accuracy vs +20 evasion = 70% hit chance
///       - Example: 90 accuracy vs -12 evasion = 100% hit chance (guaranteed hit)
///
///     Both Agility and Luck affect normal Evasion AND EvasionFriendly.
///     Entities without CFSpecialComponent are unaffected (get baseline +0).
/// </remarks>
public abstract class CFEvasionModifierSystem : EntitySystem
{
    [Dependency] protected readonly CFSharedSpecialSystem Special = default!;

    // Agility evasion: primary stat for dodging (steeper scaling)
    // Below baseline: -2 per point (4 points × -2 = -8 at AG 1)
    // Above baseline: +2.4 per point (5 points × +2.4 = +12 at AG 10)
    private const float AgilityBelowBaselineStep = 2.0f;
    private const float AgilityAboveBaselineStep = 2.4f;

    // Luck evasion: secondary stat for "lucky dodge" (moderate scaling)
    // Below baseline: -1 per point (4 points × -1 = -4 at LK 1)
    // Above baseline: +1.6 per point (5 points × +1.6 = +8 at LK 10)
    private const float LuckBelowBaselineStep = 1.0f;
    private const float LuckAboveBaselineStep = 1.6f;

    public override void Initialize()
    {
        base.Initialize();

        // Subscribe to evasion refresh event from RMC14 system
        // Note: Power Armor intentionally excluded - heavy mechanized suits don't dodge
        SubscribeLocalEvent<CFSpecialComponent, EvasionRefreshModifiersEvent>(OnEvasionRefresh);
    }

    /// <summary>
    ///     Handles evasion refresh by adding Agility and Luck bonuses/penalties.
    /// </summary>
    private void OnEvasionRefresh(Entity<CFSpecialComponent> ent, ref EvasionRefreshModifiersEvent args)
    {
        // Only modify evasion for the entity that owns the component
        if (ent.Owner != args.Entity.Owner)
            return;

        var agility = ent.Comp.Stats.GetValueOrDefault(CFSpecialStatType.Agility, CFSpecial.DefaultStatValue);
        var luck = ent.Comp.Stats.GetValueOrDefault(CFSpecialStatType.Luck, CFSpecial.DefaultStatValue);

        var agilityBonus = GetAgilityEvasionBonus(agility);
        var luckBonus = GetLuckEvasionBonus(luck);
        var totalBonus = agilityBonus + luckBonus;

        // Apply to both normal and friendly fire evasion
        args.Evasion += totalBonus;
        args.EvasionFriendly += totalBonus;
    }

    #region Static Bonus Methods

    /// <summary>
    ///     Calculates Agility evasion bonus/penalty.
    ///     Uses piecewise linear interpolation: -8 (AG 1) → 0 (AG 5) → +12 (AG 10)
    /// </summary>
    /// <param name="agility">Agility stat value (1-10)</param>
    /// <returns>Evasion modifier to apply</returns>
    public static float GetAgilityEvasionBonus(int agility)
    {
        agility = Math.Clamp(agility, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);

        if (agility < CFSpecial.DefaultStatValue)
        {
            // Below baseline: penalty (-2 per point below 5)
            return -(CFSpecial.DefaultStatValue - agility) * AgilityBelowBaselineStep;
        }
        else if (agility > CFSpecial.DefaultStatValue)
        {
            // Above baseline: bonus (+2.4 per point above 5)
            return (agility - CFSpecial.DefaultStatValue) * AgilityAboveBaselineStep;
        }

        // Baseline (AG 5): no modification
        return 0f;
    }

    /// <summary>
    ///     Calculates Luck evasion bonus/penalty.
    ///     Uses piecewise linear interpolation: -4 (LK 1) → 0 (LK 5) → +8 (LK 10)
    /// </summary>
    /// <param name="luck">Luck stat value (1-10)</param>
    /// <returns>Evasion modifier to apply</returns>
    public static float GetLuckEvasionBonus(int luck)
    {
        luck = Math.Clamp(luck, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);

        if (luck < CFSpecial.DefaultStatValue)
        {
            // Below baseline: penalty (-1 per point below 5)
            return -(CFSpecial.DefaultStatValue - luck) * LuckBelowBaselineStep;
        }
        else if (luck > CFSpecial.DefaultStatValue)
        {
            // Above baseline: bonus (+1.6 per point above 5)
            return (luck - CFSpecial.DefaultStatValue) * LuckAboveBaselineStep;
        }

        // Baseline (LK 5): no modification
        return 0f;
    }

    /// <summary>
    ///     Calculates total evasion bonus/penalty from both stats.
    /// </summary>
    /// <param name="agility">Agility stat value (1-10)</param>
    /// <param name="luck">Luck stat value (1-10)</param>
    /// <returns>Combined evasion modifier</returns>
    public static float GetTotalEvasionBonus(int agility, int luck)
    {
        return GetAgilityEvasionBonus(agility) + GetLuckEvasionBonus(luck);
    }

    #endregion

    #region Display Methods

    // Base accuracy for dodge chance calculation (from RMCProjectileAccuracyComponent default)
    private const float BaseAccuracy = 90f;

    // Base dodge chance at 0 evasion = 100 - BaseAccuracy = 10%
    private const float BaseDodgeChance = 100f - BaseAccuracy;

    /// <summary>
    ///     Calculates dodge chance percentage from evasion value.
    ///     Formula: dodge% = max(0, min(100, 10 + evasion))
    ///     Where 10 is the base miss chance (100 - 90 base accuracy).
    /// </summary>
    /// <param name="evasion">Total evasion modifier</param>
    /// <returns>Dodge chance as percentage (0-100)</returns>
    public static float GetDodgeChance(float evasion)
    {
        return Math.Clamp(BaseDodgeChance + evasion, 0f, 100f);
    }

    /// <summary>
    ///     Gets dodge chance percentage for given Agility and Luck values.
    /// </summary>
    public static float GetDodgeChance(int agility, int luck)
    {
        var evasion = GetTotalEvasionBonus(agility, luck);
        return GetDodgeChance(evasion);
    }

    /// <summary>
    ///     Gets dodge chance as formatted percentage string for UI display.
    /// </summary>
    public static string GetDodgeChanceDisplay(int agility, int luck)
    {
        var dodgeChance = GetDodgeChance(agility, luck);
        return FormatPercentage(dodgeChance);
    }

    /// <summary>
    ///     Gets total evasion bonus as string for UI display (raw value with +/- sign).
    /// </summary>
    public static string GetTotalEvasionDisplay(int agility, int luck)
    {
        var bonus = GetTotalEvasionBonus(agility, luck);
        return FormatBonus(bonus);
    }

    private static string FormatBonus(float bonus)
    {
        // Show integer if whole number, otherwise one decimal place
        if (Math.Abs(bonus % 1) < 0.01f)
            return bonus >= 0 ? $"+{bonus:F0}" : $"{bonus:F0}";

        return bonus >= 0 ? $"+{bonus:F1}" : $"{bonus:F1}";
    }

    private static string FormatPercentage(float value)
    {
        // Show integer if whole number, otherwise one decimal place
        if (Math.Abs(value % 1) < 0.01f)
            return $"{value:F0}%";

        return $"{value:F1}%";
    }

    #endregion
}
