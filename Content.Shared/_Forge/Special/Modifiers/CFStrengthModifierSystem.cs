using Content.Shared._Forge.Storage;
using Content.Shared.Projectiles;
using Content.Shared.Prying.Components;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee.Events;

namespace Content.Shared._Forge.Special.Modifiers;

/// <summary>
///     Shared system for Strength-based modifiers.
///     Modifies melee damage, thrown damage, embed extraction time, and door prying time based on Strength stat.
/// </summary>
/// <remarks>
///     Formulas use piecewise linear interpolation centered on DefaultStatValue (5 = 100%):
///     - Weapon/Throw: 50% (STR 1) → 100% (STR 5) → 150% (STR 10)
///     - Unarmed: 30% (STR 1) → 100% (STR 5) → 200% (STR 10)
/// </remarks>
public abstract class CFStrengthModifierSystem : EntitySystem
{
    [Dependency] protected readonly CFSharedSpecialSystem Special = default!;

    // Baseline multiplier at DefaultStatValue (STR 5)
    private const float BaselineMultiplier = 1.0f;

    // Weapon and throw multiplier range: 50% (STR 1) → 100% (STR 5) → 150% (STR 10)
    private const float WeaponMinMultiplier = 0.5f;
    private const float WeaponMaxMultiplier = 1.5f;

    // Unarmed multiplier range: 30% (STR 1) → 100% (STR 5) → 200% (STR 10)
    private const float UnarmedMinMultiplier = 0.3f;
    private const float UnarmedMaxMultiplier = 2.0f;

    // Pre-calculated steps for weapon (centered on baseline)
    // Below baseline: (1.0 - 0.5) / (5 - 1) = 0.125 per point
    // Above baseline: (1.5 - 1.0) / (10 - 5) = 0.10 per point
    private const float WeaponBelowBaselineStep = (BaselineMultiplier - WeaponMinMultiplier) / (CFSpecial.DefaultStatValue - CFSpecial.MinStatValue);
    private const float WeaponAboveBaselineStep = (WeaponMaxMultiplier - BaselineMultiplier) / (CFSpecial.MaxStatValue - CFSpecial.DefaultStatValue);

    // Pre-calculated steps for unarmed (centered on baseline)
    // Below baseline: (1.0 - 0.3) / (5 - 1) = 0.175 per point
    // Above baseline: (2.0 - 1.0) / (10 - 5) = 0.20 per point
    private const float UnarmedBelowBaselineStep = (BaselineMultiplier - UnarmedMinMultiplier) / (CFSpecial.DefaultStatValue - CFSpecial.MinStatValue);
    private const float UnarmedAboveBaselineStep = (UnarmedMaxMultiplier - BaselineMultiplier) / (CFSpecial.MaxStatValue - CFSpecial.DefaultStatValue);

    public override void Initialize()
    {
        base.Initialize();

        // Melee damage - event is raised on WEAPON entity
        SubscribeLocalEvent<GetMeleeDamageEvent>(OnGetMeleeDamage);

        // Thrown damage - event is raised on THROWN ITEM entity
        SubscribeLocalEvent<GetThrownDamageEvent>(OnGetThrownDamage);

        // Embed extraction time - event is raised on EMBEDDED ITEM entity
        SubscribeLocalEvent<GetEmbedRemovalTimeEvent>(OnGetEmbedRemovalTime);

        // Pry time - event is raised on DOOR entity (Brute Force)
        SubscribeLocalEvent<GetPryTimeModifierEvent>(OnGetPryTimeModifier);

        // CFSpecialLock pry time - broadcast event for crate prying (Brute Force)
        SubscribeLocalEvent<CFGetPryTimeModifierEvent>(OnGetCFPryTimeModifier);
    }

    /// <summary>
    ///     Handles melee damage calculation by applying Strength modifier.
    /// </summary>
    private void OnGetMeleeDamage(ref GetMeleeDamageEvent args)
    {
        var strength = Special.GetStat(args.User, CFSpecialStatType.Strength);

        // Unarmed detection: when attacking without a weapon, User == Weapon
        // This is the same pattern used by SkillsSystem
        bool isUnarmed = args.User == args.Weapon;

        float multiplier = isUnarmed
            ? GetUnarmedMultiplier(strength)
            : GetWeaponMultiplier(strength);

        args.Damage *= multiplier;
    }

    /// <summary>
    ///     Handles thrown damage calculation by applying Strength modifier.
    ///     Uses same multiplier as melee weapons (50% → 100% → 150%).
    /// </summary>
    private void OnGetThrownDamage(ref GetThrownDamageEvent args)
    {
        if (args.Thrower == null)
            return;

        var strength = Special.GetStat(args.Thrower.Value, CFSpecialStatType.Strength);
        args.Damage *= GetWeaponMultiplier(strength);
    }

    /// <summary>
    ///     Handles embed extraction time by applying Strength modifier.
    ///     Higher Strength = faster extraction (inverse multiplier).
    ///     STR 1 = 200% time, STR 5 = 100% time, STR 10 = 67% time
    /// </summary>
    private void OnGetEmbedRemovalTime(ref GetEmbedRemovalTimeEvent args)
    {
        var strength = Special.GetStat(args.User, CFSpecialStatType.Strength);
        args.RemovalTime /= GetWeaponMultiplier(strength);
    }

    /// <summary>
    ///     Handles door prying time by applying Strength modifier (Brute Force).
    ///     Higher Strength = faster prying (inverse multiplier).
    ///     STR 1 = 200% time, STR 5 = 100% time, STR 10 = 67% time
    /// </summary>
    private void OnGetPryTimeModifier(ref GetPryTimeModifierEvent args)
    {
        var strength = Special.GetStat(args.User, CFSpecialStatType.Strength);
        args.PryTimeModifier /= GetWeaponMultiplier(strength);
    }

    /// <summary>
    ///     Handles CFSpecialLock crate prying time by applying Strength modifier (Brute Force).
    ///     Higher Strength = faster prying (inverse multiplier).
    ///     STR 1 = 200% time, STR 5 = 100% time, STR 10 = 67% time
    /// </summary>
    private void OnGetCFPryTimeModifier(ref CFGetPryTimeModifierEvent args)
    {
        var strength = Special.GetStat(args.User, CFSpecialStatType.Strength);
        args.TimeModifier /= GetWeaponMultiplier(strength);
    }

    /// <summary>
    ///     Calculates weapon/throw damage multiplier based on Strength.
    ///     Uses piecewise linear interpolation: 50% (STR 1) → 100% (STR 5) → 150% (STR 10)
    /// </summary>
    /// <param name="strength">Strength stat value (1-10)</param>
    /// <returns>Multiplier to apply to damage/throw speed</returns>
    public static float GetWeaponMultiplier(int strength)
    {
        strength = Math.Clamp(strength, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);

        // Piecewise linear: different slopes below and above baseline (STR 5)
        if (strength <= CFSpecial.DefaultStatValue)
            return BaselineMultiplier + (strength - CFSpecial.DefaultStatValue) * WeaponBelowBaselineStep;
        else
            return BaselineMultiplier + (strength - CFSpecial.DefaultStatValue) * WeaponAboveBaselineStep;
    }

    /// <summary>
    ///     Calculates unarmed damage multiplier based on Strength.
    ///     Uses piecewise linear interpolation: 30% (STR 1) → 100% (STR 5) → 200% (STR 10)
    /// </summary>
    /// <param name="strength">Strength stat value (1-10)</param>
    /// <returns>Multiplier to apply to unarmed damage</returns>
    public static float GetUnarmedMultiplier(int strength)
    {
        strength = Math.Clamp(strength, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);

        // Piecewise linear: different slopes below and above baseline (STR 5)
        if (strength <= CFSpecial.DefaultStatValue)
            return BaselineMultiplier + (strength - CFSpecial.DefaultStatValue) * UnarmedBelowBaselineStep;
        else
            return BaselineMultiplier + (strength - CFSpecial.DefaultStatValue) * UnarmedAboveBaselineStep;
    }

    /// <summary>
    ///     Gets weapon multiplier as percentage string for UI display.
    /// </summary>
    public static string GetWeaponMultiplierDisplay(int strength)
    {
        var multiplier = GetWeaponMultiplier(strength);
        return $"{multiplier * 100:F0}%";
    }

    /// <summary>
    ///     Gets unarmed multiplier as percentage string for UI display.
    /// </summary>
    public static string GetUnarmedMultiplierDisplay(int strength)
    {
        var multiplier = GetUnarmedMultiplier(strength);
        return $"{multiplier * 100:F0}%";
    }
}
