using Content.Shared._Forge.Storage;
using Content.Shared.Movement.Systems;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;

namespace Content.Shared._Forge.Special.Modifiers;

/// <summary>
///     Shared system for Agility-based modifiers.
///     Modifies movement speed, melee attack rate, and lockpicking speed.
/// </summary>
/// <remarks>
///     Formulas use piecewise linear interpolation centered on DefaultStatValue (5 = 100%):
///     - Movement Speed: 80% (AG 1) → 100% (AG 5) → 120% (AG 10)
///     - Attack Speed: 60% (AG 1) → 100% (AG 5) → 140% (AG 10)
///     - Lockpicking Speed: Uses same formula as Attack Speed (inverse modifier on time)
///
///     Note: Terrain slowdown (water, spider web) is NOT separately modified.
///     The base movement speed modifier already affects all movement, including on terrain.
///     Example: AG 10 (120% base) × water (50%) = 60% speed in water.
///
///     Players without CFSpecialComponent are not affected - vanilla behavior preserved.
/// </remarks>
public abstract class CFAgilityModifierSystem : EntitySystem
{
    [Dependency] protected readonly CFSharedSpecialSystem Special = default!;

    // Baseline multiplier at DefaultStatValue (AG 5)
    private const float BaselineMultiplier = 1.0f;

    // Movement Speed multiplier range: 80% (AG 1) → 100% (AG 5) → 120% (AG 10)
    private const float MoveMinMultiplier = 0.8f;
    private const float MoveMaxMultiplier = 1.2f;

    // Attack Speed multiplier range: 60% (AG 1) → 100% (AG 5) → 140% (AG 10)
    private const float AttackMinMultiplier = 0.6f;
    private const float AttackMaxMultiplier = 1.4f;

    // Pre-calculated steps for movement speed (centered on baseline)
    // Below baseline: (1.0 - 0.8) / (5 - 1) = 0.05 per point
    // Above baseline: (1.2 - 1.0) / (10 - 5) = 0.04 per point
    private const float MoveBelowBaselineStep = (BaselineMultiplier - MoveMinMultiplier) / (CFSpecial.DefaultStatValue - CFSpecial.MinStatValue);
    private const float MoveAboveBaselineStep = (MoveMaxMultiplier - BaselineMultiplier) / (CFSpecial.MaxStatValue - CFSpecial.DefaultStatValue);

    // Pre-calculated steps for attack speed (centered on baseline)
    // Below baseline: (1.0 - 0.6) / (5 - 1) = 0.10 per point
    // Above baseline: (1.4 - 1.0) / (10 - 5) = 0.08 per point
    private const float AttackBelowBaselineStep = (BaselineMultiplier - AttackMinMultiplier) / (CFSpecial.DefaultStatValue - CFSpecial.MinStatValue);
    private const float AttackAboveBaselineStep = (AttackMaxMultiplier - BaselineMultiplier) / (CFSpecial.MaxStatValue - CFSpecial.DefaultStatValue);

    public override void Initialize()
    {
        base.Initialize();

        // Movement speed (affects all movement including on terrain)
        SubscribeLocalEvent<CFSpecialComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshMovement);

        // Melee attack rate (filter by MeleeWeaponComponent since event is raised on weapon)
        SubscribeLocalEvent<MeleeWeaponComponent, GetMeleeAttackRateEvent>(OnMeleeAttackRate);

        // Lockpicking speed (for SPECIAL-locked crates)
        SubscribeLocalEvent<CFGetLockpickTimeModifierEvent>(OnGetLockpickTime);
    }

    /// <summary>
    ///     Handles movement speed modification by applying Agility modifier.
    ///     AG 1 = 80%, AG 5 = 100%, AG 10 = 120%
    /// </summary>
    private void OnRefreshMovement(Entity<CFSpecialComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        var agility = ent.Comp.Stats.GetValueOrDefault(CFSpecialStatType.Agility, CFSpecial.DefaultStatValue);

        // Early exit: AG 5 is baseline (multiplier = 1.0), no modification needed
        if (agility == CFSpecial.DefaultStatValue)
            return;

        var multiplier = GetMoveSpeedMultiplier(agility);
        args.ModifySpeed(multiplier, multiplier);
    }

    /// <summary>
    ///     Handles melee attack rate modification by applying Agility modifier.
    ///     AG 1 = 60%, AG 5 = 100%, AG 10 = 140%
    /// </summary>
    private void OnMeleeAttackRate(Entity<MeleeWeaponComponent> weapon, ref GetMeleeAttackRateEvent args)
    {
        var agility = Special.GetStat(args.User, CFSpecialStatType.Agility);

        // Early exit: AG 5 is baseline (multiplier = 1.0), no modification needed
        if (agility == CFSpecial.DefaultStatValue)
            return;

        var multiplier = GetAttackSpeedMultiplier(agility);
        args.Multipliers *= multiplier;
    }

    /// <summary>
    ///     Handles lockpicking time modification by applying Agility modifier.
    ///     Higher Agility = faster lockpicking (inverse multiplier).
    ///     AG 1 = 167% time, AG 5 = 100% time, AG 10 = 71% time
    /// </summary>
    private void OnGetLockpickTime(ref CFGetLockpickTimeModifierEvent args)
    {
        var agility = Special.GetStat(args.User, CFSpecialStatType.Agility);

        // Early exit: AG 5 is baseline, no modification needed
        if (agility == CFSpecial.DefaultStatValue)
            return;

        // Higher Agility = faster lockpicking (divide time by multiplier)
        args.TimeModifier /= GetAttackSpeedMultiplier(agility);
    }

    #region Static Multiplier Methods

    /// <summary>
    ///     Calculates movement speed multiplier based on Agility.
    ///     Uses piecewise linear interpolation: 80% (AG 1) → 100% (AG 5) → 120% (AG 10)
    /// </summary>
    /// <param name="agility">Agility stat value (1-10)</param>
    /// <returns>Multiplier to apply to movement speed</returns>
    public static float GetMoveSpeedMultiplier(int agility)
    {
        agility = Math.Clamp(agility, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);

        // Piecewise linear: different slopes below and above baseline (AG 5)
        if (agility <= CFSpecial.DefaultStatValue)
            return BaselineMultiplier + (agility - CFSpecial.DefaultStatValue) * MoveBelowBaselineStep;
        else
            return BaselineMultiplier + (agility - CFSpecial.DefaultStatValue) * MoveAboveBaselineStep;
    }

    /// <summary>
    ///     Calculates attack speed multiplier based on Agility.
    ///     Uses piecewise linear interpolation: 60% (AG 1) → 100% (AG 5) → 140% (AG 10)
    /// </summary>
    /// <param name="agility">Agility stat value (1-10)</param>
    /// <returns>Multiplier to apply to attack rate</returns>
    public static float GetAttackSpeedMultiplier(int agility)
    {
        agility = Math.Clamp(agility, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);

        if (agility <= CFSpecial.DefaultStatValue)
            return BaselineMultiplier + (agility - CFSpecial.DefaultStatValue) * AttackBelowBaselineStep;
        else
            return BaselineMultiplier + (agility - CFSpecial.DefaultStatValue) * AttackAboveBaselineStep;
    }

    #endregion

    #region Display Methods

    /// <summary>
    ///     Gets movement speed multiplier as percentage string for UI display.
    /// </summary>
    public static string GetMoveSpeedDisplay(int agility)
    {
        var multiplier = GetMoveSpeedMultiplier(agility);
        return $"{multiplier * 100:F0}%";
    }

    /// <summary>
    ///     Gets attack speed multiplier as percentage string for UI display.
    /// </summary>
    public static string GetAttackSpeedDisplay(int agility)
    {
        var multiplier = GetAttackSpeedMultiplier(agility);
        return $"{multiplier * 100:F0}%";
    }

    #endregion
}
