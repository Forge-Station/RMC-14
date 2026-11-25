using Content.Shared._Forge.PowerArmor;
using Content.Shared._RMC14.Attachable.Components;
using Content.Shared.Hands;
using Content.Shared.Hands.Components;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Content.Shared.Wieldable;
using Robust.Shared.Containers;
using Robust.Shared.Maths;

namespace Content.Shared._Forge.Special.Modifiers;

/// <summary>
///     Shared system for Perception-based weapon accuracy modifiers.
///     Modifies weapon spread (MinAngle/MaxAngle) and bullet spread based on Perception stat.
/// </summary>
/// <remarks>
///     Formula uses piecewise linear interpolation centered on DefaultStatValue (5 = 100%):
///     - Accuracy: 50% (PER 1) → 100% (PER 5) → 150% (PER 10)
///     Where accuracy inversely affects spread: high accuracy = low spread
///
///     Players without CFSpecialComponent are not affected - vanilla behavior preserved.
/// </remarks>
public abstract class CFPerceptionAccuracySystem : EntitySystem
{
    [Dependency] private readonly SharedContainerSystem _container = default!;
    [Dependency] private readonly SharedGunSystem _gun = default!;
    [Dependency] private readonly CFSharedSpecialSystem _special = default!;

    // Baseline multiplier at DefaultStatValue (PER 5)
    private const float BaselineMultiplier = 1.0f;

    // Accuracy multiplier range: 50% (PER 1) → 100% (PER 5) → 150% (PER 10)
    // This is used to calculate spread modifier (inverse relationship)
    private const float AccuracyMinMultiplier = 0.5f;
    private const float AccuracyMaxMultiplier = 1.5f;

    // Pre-calculated steps for accuracy (centered on baseline)
    // Below baseline: (1.0 - 0.5) / (5 - 1) = 0.125 per point
    // Above baseline: (1.5 - 1.0) / (10 - 5) = 0.10 per point
    private const float BelowBaselineStep = (BaselineMultiplier - AccuracyMinMultiplier) / (CFSpecial.DefaultStatValue - CFSpecial.MinStatValue);
    private const float AboveBaselineStep = (AccuracyMaxMultiplier - BaselineMultiplier) / (CFSpecial.MaxStatValue - CFSpecial.DefaultStatValue);

    public override void Initialize()
    {
        base.Initialize();

        // Gun modifiers - MUST subscribe with GunComponent because event is directed to gun entity
        SubscribeLocalEvent<GunComponent, GunRefreshModifiersEvent>(OnGunRefreshModifiers);

        // Refresh modifiers when gun changes hands (picked up by different player)
        SubscribeLocalEvent<GunComponent, GotEquippedHandEvent>(OnGunEquippedHand);

        // Also refresh when gun is dropped - ensures next owner gets correct modifiers
        SubscribeLocalEvent<GunComponent, GotUnequippedHandEvent>(OnGunUnequippedHand);

        // Refresh modifiers when gun is wielded/unwielded (affects base spread values)
        SubscribeLocalEvent<GunComponent, ItemWieldedEvent>(OnGunWielded);
        SubscribeLocalEvent<GunComponent, ItemUnwieldedEvent>(OnGunUnwielded);
    }

    /// <summary>
    ///     When gun is picked up by a player, refresh modifiers to apply their Perception.
    /// </summary>
    /// <remarks>
    ///     No need to refresh other guns - Perception doesn't change when picking up a weapon.
    ///     Each gun gets its own refresh when equipped.
    /// </remarks>
    private void OnGunEquippedHand(Entity<GunComponent> gun, ref GotEquippedHandEvent args)
    {
        _gun.RefreshModifiers(gun.Owner);
    }

    /// <summary>
    ///     When gun is dropped, refresh its modifiers to clear Perception bonus.
    /// </summary>
    private void OnGunUnequippedHand(Entity<GunComponent> gun, ref GotUnequippedHandEvent args)
    {
        _gun.RefreshModifiers(gun.Owner);
    }

    /// <summary>
    ///     When gun is wielded, refresh modifiers to recalculate Perception effects.
    ///     Base MinAngle/MaxAngle change when wielded, so our multiplier must be reapplied.
    /// </summary>
    private void OnGunWielded(Entity<GunComponent> gun, ref ItemWieldedEvent args)
    {
        _gun.RefreshModifiers(gun.Owner);
    }

    /// <summary>
    ///     When gun is unwielded, refresh modifiers to recalculate Perception effects.
    ///     Base MinAngle/MaxAngle change when unwielded, so our multiplier must be reapplied.
    /// </summary>
    private void OnGunUnwielded(Entity<GunComponent> gun, ref ItemUnwieldedEvent args)
    {
        _gun.RefreshModifiers(gun.Owner);
    }

    /// <summary>
    ///     Handles gun modifier refresh by applying Perception-based modifiers.
    ///     Modifies MinAngle, MaxAngle, and CameraRecoilScalar based on Perception stat.
    /// </summary>
    /// <remarks>
    ///     Spread modifier affects accuracy cone; recoil modifier affects camera shake.
    ///     Both use the same formula: high Perception = less spread/recoil.
    /// </remarks>
    private void OnGunRefreshModifiers(Entity<GunComponent> gun, ref GunRefreshModifiersEvent args)
    {
        if (!TryGetGunUser(gun.Owner, out var user))
            return;

        // Only affect players with CFSpecialComponent or Power Armor (inherits pilot's stats)
        if (!HasComp<CFSpecialComponent>(user) && !HasComp<CFPowerArmorComponent>(user))
            return;

        var perception = _special.GetStat(user, CFSpecialStatType.Perception);

        // Early exit: PER 5 is baseline (multiplier = 1.0), no modification needed
        if (perception == CFSpecial.DefaultStatValue)
            return;

        var spreadModifier = GetSpreadModifier(perception);
        var accuracyMultiplier = GetAccuracyMultiplier(perception);

        // Apply modifier to angles (spread is inverse to accuracy)
        // Round to 2 decimal places in degrees to eliminate floating point noise
        args.MinAngle = Angle.FromDegrees(Math.Round(args.MinAngle.Degrees * spreadModifier, 2));
        args.MaxAngle = Angle.FromDegrees(Math.Round(args.MaxAngle.Degrees * spreadModifier, 2));

        // AngleIncrease: how much spread grows per shot (low PER = more increase)
        // PER 1: ×2.0, PER 5: ×1.0, PER 10: ×0.67
        args.AngleIncrease = Angle.FromDegrees(Math.Round(args.AngleIncrease.Degrees * spreadModifier, 2));

        // AngleDecay: how fast spread recovers per second (low PER = slower recovery)
        // PER 1: ×0.5, PER 5: ×1.0, PER 10: ×1.5
        args.AngleDecay = Angle.FromDegrees(Math.Round(args.AngleDecay.Degrees * accuracyMultiplier, 2));

        // Apply same modifier to camera recoil (high PER = steadier aim = less shake)
        // PER 1: ×2.0 (more shake), PER 5: ×1.0 (baseline), PER 10: ×0.67 (less shake)
        args.CameraRecoilScalar *= spreadModifier;
    }

    /// <summary>
    ///     Tries to get the user holding the gun.
    ///     Validates that the owner has HandsComponent (excludes turrets/NPCs without hands).
    ///     Supports AttachableHolderComponent for weapons with underbarrel attachments.
    /// </summary>
    private bool TryGetGunUser(EntityUid gun, out EntityUid user)
    {
        user = default;

        if (!_container.TryGetContainingContainer((gun, null), out var container))
            return false;

        // Check if owner has hands (excludes turrets, NPCs without HandsComponent)
        if (TryComp<HandsComponent>(container.Owner, out _))
        {
            user = container.Owner;
            return true;
        }

        // Support for AttachableHolderComponent (underbarrel weapons, etc.)
        // If the gun is mounted on another weapon as a superseding attachable,
        // recursively find the actual user holding the parent weapon
        if (TryComp<AttachableHolderComponent>(container.Owner, out var holder) &&
            holder.SupercedingAttachable == gun)
        {
            return TryGetGunUser(container.Owner, out user);
        }

        return false;
    }

    /// <summary>
    ///     Calculates spread modifier based on Perception.
    ///     Higher Perception = lower spread (better accuracy).
    ///     Uses inverse of accuracy multiplier: 200% (PER 1) → 100% (PER 5) → 67% (PER 10)
    /// </summary>
    /// <param name="perception">Perception stat value (1-10)</param>
    /// <returns>Modifier to apply to spread (inverse of accuracy)</returns>
    public static float GetSpreadModifier(int perception)
    {
        // Get accuracy multiplier first
        var accuracyMultiplier = GetAccuracyMultiplier(perception);

        // Spread is inverse of accuracy: higher accuracy = lower spread
        return 1.0f / accuracyMultiplier;
    }

    /// <summary>
    ///     Calculates accuracy multiplier based on Perception.
    ///     Uses piecewise linear interpolation: 50% (PER 1) → 100% (PER 5) → 150% (PER 10)
    /// </summary>
    /// <param name="perception">Perception stat value (1-10)</param>
    /// <returns>Accuracy multiplier (higher = better)</returns>
    public static float GetAccuracyMultiplier(int perception)
    {
        perception = Math.Clamp(perception, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);

        // Piecewise linear: different slopes below and above baseline (PER 5)
        if (perception <= CFSpecial.DefaultStatValue)
            return BaselineMultiplier + (perception - CFSpecial.DefaultStatValue) * BelowBaselineStep;
        else
            return BaselineMultiplier + (perception - CFSpecial.DefaultStatValue) * AboveBaselineStep;
    }

    /// <summary>
    ///     Gets accuracy multiplier as percentage string for UI display.
    /// </summary>
    public static string GetAccuracyMultiplierDisplay(int perception)
    {
        var multiplier = GetAccuracyMultiplier(perception);
        return $"{multiplier * 100:F0}%";
    }

    /// <summary>
    ///     Gets spread modifier as percentage string for UI display.
    /// </summary>
    public static string GetSpreadModifierDisplay(int perception)
    {
        var modifier = GetSpreadModifier(perception);
        return $"{modifier * 100:F0}%";
    }
}
