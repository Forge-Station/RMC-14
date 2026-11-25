using Content.Shared._Forge.Mobs;
using Content.Shared.Mobs;

namespace Content.Shared._Forge.Special.Modifiers;

/// <summary>
///     Shared base system for Endurance-based modifiers.
///     Contains static calculation methods accessible from both server and client (UI).
/// </summary>
/// <remarks>
///     Formulas use piecewise linear interpolation centered on DefaultStatValue (5 = 100%):
///     - HP:         70% (END 1) → 100% (END 5) → 150% (END 10)
///     - Fire:      120% damage (END 1) → 100% (END 5) → 80% damage (END 10)
///     - Explosion: 120% damage (END 1) → 100% (END 5) → 80% damage (END 10)
///     - Metabolism: 70% speed (END 1) → 100% (END 5) → 150% speed (END 10)
/// </remarks>
public abstract class CFEnduranceModifierSystem : EntitySystem
{
    [Dependency] protected readonly CFSharedSpecialSystem Special = default!;

    #region Constants

    // Baseline multiplier at DefaultStatValue (END 5)
    protected const float BaselineMultiplier = 1.0f;

    // HP multiplier range: 70% (END 1) → 100% (END 5) → 150% (END 10)
    protected const float HPMinMultiplier = 0.7f;
    protected const float HPMaxMultiplier = 1.5f;

    // Fire/Explosion damage multiplier range: 120% (END 1) → 100% (END 5) → 80% (END 10)
    // Higher END = less damage taken (inverse relationship)
    protected const float DamageMinMultiplier = 0.8f;  // END 10: 80% damage taken
    protected const float DamageMaxMultiplier = 1.2f;  // END 1: 120% damage taken

    // Metabolism multiplier range: 70% (END 1) → 100% (END 5) → 150% (END 10)
    protected const float MetabolismMinMultiplier = 0.7f;
    protected const float MetabolismMaxMultiplier = 1.5f;

    // Stamina threshold multiplier range: 70% (END 1) → 100% (END 5) → 150% (END 10)
    protected const float StaminaMinMultiplier = 0.7f;
    protected const float StaminaMaxMultiplier = 1.5f;

    // Pre-calculated steps for HP (centered on baseline)
    // Below baseline: (1.0 - 0.7) / (5 - 1) = 0.075 per point
    // Above baseline: (1.5 - 1.0) / (10 - 5) = 0.10 per point
    private const float HPBelowBaselineStep = (BaselineMultiplier - HPMinMultiplier) / (CFSpecial.DefaultStatValue - CFSpecial.MinStatValue);
    private const float HPAboveBaselineStep = (HPMaxMultiplier - BaselineMultiplier) / (CFSpecial.MaxStatValue - CFSpecial.DefaultStatValue);

    // Pre-calculated steps for damage (inverse: higher END = lower multiplier)
    // Below baseline: (1.2 - 1.0) / (5 - 1) = 0.05 per point (damage increases)
    // Above baseline: (1.0 - 0.8) / (10 - 5) = 0.04 per point (damage decreases)
    private const float DamageBelowBaselineStep = (DamageMaxMultiplier - BaselineMultiplier) / (CFSpecial.DefaultStatValue - CFSpecial.MinStatValue);
    private const float DamageAboveBaselineStep = (BaselineMultiplier - DamageMinMultiplier) / (CFSpecial.MaxStatValue - CFSpecial.DefaultStatValue);

    // Pre-calculated steps for metabolism
    // Below baseline: (1.0 - 0.7) / (5 - 1) = 0.075 per point
    // Above baseline: (1.5 - 1.0) / (10 - 5) = 0.10 per point
    private const float MetabolismBelowBaselineStep = (BaselineMultiplier - MetabolismMinMultiplier) / (CFSpecial.DefaultStatValue - CFSpecial.MinStatValue);
    private const float MetabolismAboveBaselineStep = (MetabolismMaxMultiplier - BaselineMultiplier) / (CFSpecial.MaxStatValue - CFSpecial.DefaultStatValue);

    // Pre-calculated steps for stamina
    // Below baseline: (1.0 - 0.7) / (5 - 1) = 0.075 per point
    // Above baseline: (1.5 - 1.0) / (10 - 5) = 0.10 per point
    private const float StaminaBelowBaselineStep = (BaselineMultiplier - StaminaMinMultiplier) / (CFSpecial.DefaultStatValue - CFSpecial.MinStatValue);
    private const float StaminaAboveBaselineStep = (StaminaMaxMultiplier - BaselineMultiplier) / (CFSpecial.MaxStatValue - CFSpecial.DefaultStatValue);

    #endregion

    public override void Initialize()
    {
        base.Initialize();

        // Subscribe to HP threshold modifier event (shared event, works in client/server)
        SubscribeLocalEvent<CFSpecialComponent, CFGetMobThresholdModifierEvent>(OnGetMobThresholdModifier);
    }

    #region Event Handlers

    /// <summary>
    ///     Modifies HP thresholds based on Endurance.
    ///     END 1 = 70% HP, END 5 = normal, END 10 = 150% HP.
    /// </summary>
    private void OnGetMobThresholdModifier(Entity<CFSpecialComponent> ent, ref CFGetMobThresholdModifierEvent args)
    {
        // Only modify Critical and Dead thresholds
        if (args.TargetState != MobState.Critical && args.TargetState != MobState.Dead)
            return;

        var endurance = Special.GetStat(ent.Owner, CFSpecialStatType.Endurance);
        args.Multiplier *= GetHPMultiplier(endurance);
    }

    #endregion

    #region Multiplier Calculations

    /// <summary>
    ///     Calculates HP multiplier based on Endurance.
    ///     Uses piecewise linear interpolation: 70% (END 1) → 100% (END 5) → 150% (END 10)
    /// </summary>
    public static float GetHPMultiplier(int endurance)
    {
        endurance = Math.Clamp(endurance, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);

        if (endurance <= CFSpecial.DefaultStatValue)
            return BaselineMultiplier - (CFSpecial.DefaultStatValue - endurance) * HPBelowBaselineStep;
        else
            return BaselineMultiplier + (endurance - CFSpecial.DefaultStatValue) * HPAboveBaselineStep;
    }

    /// <summary>
    ///     Calculates fire/explosion damage multiplier based on Endurance.
    ///     Uses piecewise linear interpolation: 120% (END 1) → 100% (END 5) → 80% (END 10)
    ///     Note: This is INVERSE - higher Endurance = LOWER multiplier = LESS damage.
    /// </summary>
    public static float GetDamageMultiplier(int endurance)
    {
        endurance = Math.Clamp(endurance, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);

        // Inverse relationship: lower END = higher multiplier (more damage)
        if (endurance <= CFSpecial.DefaultStatValue)
            return BaselineMultiplier + (CFSpecial.DefaultStatValue - endurance) * DamageBelowBaselineStep;
        else
            return BaselineMultiplier - (endurance - CFSpecial.DefaultStatValue) * DamageAboveBaselineStep;
    }

    /// <summary>
    ///     Calculates metabolism speed multiplier based on Endurance.
    ///     Uses piecewise linear interpolation: 70% (END 1) → 100% (END 5) → 150% (END 10)
    /// </summary>
    public static float GetMetabolismMultiplier(int endurance)
    {
        endurance = Math.Clamp(endurance, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);

        if (endurance <= CFSpecial.DefaultStatValue)
            return BaselineMultiplier - (CFSpecial.DefaultStatValue - endurance) * MetabolismBelowBaselineStep;
        else
            return BaselineMultiplier + (endurance - CFSpecial.DefaultStatValue) * MetabolismAboveBaselineStep;
    }

    /// <summary>
    ///     Calculates stamina threshold multiplier based on Endurance.
    ///     Uses piecewise linear interpolation: 70% (END 1) → 100% (END 5) → 150% (END 10)
    /// </summary>
    public static float GetStaminaMultiplier(int endurance)
    {
        endurance = Math.Clamp(endurance, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);

        if (endurance <= CFSpecial.DefaultStatValue)
            return BaselineMultiplier - (CFSpecial.DefaultStatValue - endurance) * StaminaBelowBaselineStep;
        else
            return BaselineMultiplier + (endurance - CFSpecial.DefaultStatValue) * StaminaAboveBaselineStep;
    }

    #endregion

    #region UI Display Helpers

    /// <summary>
    ///     Gets HP multiplier as percentage string for UI display.
    /// </summary>
    public static string GetHPMultiplierDisplay(int endurance)
    {
        var multiplier = GetHPMultiplier(endurance);
        return $"{multiplier * 100:F0}%";
    }

    /// <summary>
    ///     Gets fire resistance as percentage string for UI display.
    ///     Shows effective protection (80% at END 1, 100% at END 5, 120% at END 10).
    ///     Formula: 2 - DamageMultiplier (inverted for intuitive display).
    /// </summary>
    public static string GetFireResistanceDisplay(int endurance)
    {
        var damageMultiplier = GetDamageMultiplier(endurance);
        var effectiveProtection = (2f - damageMultiplier) * 100f;
        return $"{effectiveProtection:F0}%";
    }

    /// <summary>
    ///     Gets explosion resistance as percentage string for UI display.
    ///     Shows effective protection (80% at END 1, 100% at END 5, 120% at END 10).
    ///     Formula: 2 - DamageMultiplier (inverted for intuitive display).
    /// </summary>
    public static string GetExplosionResistanceDisplay(int endurance)
    {
        var damageMultiplier = GetDamageMultiplier(endurance);
        var effectiveProtection = (2f - damageMultiplier) * 100f;
        return $"{effectiveProtection:F0}%";
    }

    /// <summary>
    ///     Gets metabolism speed multiplier as percentage string for UI display.
    /// </summary>
    public static string GetMetabolismMultiplierDisplay(int endurance)
    {
        var multiplier = GetMetabolismMultiplier(endurance);
        return $"{multiplier * 100:F0}%";
    }

    /// <summary>
    ///     Gets radiation resistance as percentage string for UI display.
    ///     Shows effective protection (80% at END 1, 100% at END 5, 120% at END 10).
    ///     Formula: 2 - DamageMultiplier (inverted for intuitive display).
    /// </summary>
    public static string GetRadiationResistanceDisplay(int endurance)
    {
        var damageMultiplier = GetDamageMultiplier(endurance);
        var effectiveProtection = (2f - damageMultiplier) * 100f;
        return $"{effectiveProtection:F0}%";
    }

    /// <summary>
    ///     Gets stamina threshold multiplier as percentage string for UI display.
    /// </summary>
    public static string GetStaminaMultiplierDisplay(int endurance)
    {
        var multiplier = GetStaminaMultiplier(endurance);
        return $"{multiplier * 100:F0}%";
    }

    /// <summary>
    ///     Gets poison resistance as percentage string for UI display.
    ///     Uses same formula as radiation resistance.
    /// </summary>
    public static string GetPoisonResistanceDisplay(int endurance) => GetRadiationResistanceDisplay(endurance);

    /// <summary>
    ///     Gets cold resistance as percentage string for UI display.
    ///     Uses same formula as radiation resistance.
    /// </summary>
    public static string GetColdResistanceDisplay(int endurance) => GetRadiationResistanceDisplay(endurance);

    /// <summary>
    ///     Gets asphyxiation resistance as percentage string for UI display.
    ///     Uses same formula as radiation resistance.
    /// </summary>
    public static string GetAsphyxiationResistanceDisplay(int endurance) => GetRadiationResistanceDisplay(endurance);

    #endregion
}
