using System.Numerics;
using Content.Shared.Camera;
using Content.Shared._Forge.Camera;
using Content.Shared._Forge.PowerArmor;
using Content.Shared.Movement.Systems;

namespace Content.Shared._Forge.Special.Modifiers;

/// <summary>
///     Shared system for Perception-based modifiers.
///     Modifies PVS (view range) and Zoom based on Perception stat.
/// </summary>
/// <remarks>
///     Formula uses piecewise linear interpolation centered on DefaultStatValue (5 = 100%):
///     - Vision Range: 80% (PER 1) → 100% (PER 5) → 120% (PER 10)
///     - PVS Buffer: +20% beyond zoom to prevent objects disappearing at edges
///     Only affects base vision, NOT binoculars/scopes.
///     Optimized for performance (reduced from ±40% to ±20%).
/// </remarks>
public abstract class CFPerceptionModifierSystem : EntitySystem
{
    [Dependency] protected readonly CFSharedSpecialSystem Special = default!;
    [Dependency] private readonly SharedContentEyeSystem _contentEye = default!;

    // Baseline scale at DefaultStatValue (PER 5)
    private const float BaselineScale = 0f;

    // Vision range scale: 80% (PER 1) → 100% (PER 5) → 120% (PER 10)
    // Optimized for performance: reduced from ±40% to ±20%
    private const float MinScale = -0.2f;   // PER 1 = 80%
    private const float MaxScale = 0.2f;    // PER 10 = 120%

    // Extra PVS buffer beyond zoom to prevent objects disappearing at edges
    private const float PvsExtraBuffer = 0.2f;

    // Pre-calculated steps (centered on baseline)
    // Below baseline: (0 - (-0.2)) / (5 - 1) = 0.05 per point
    // Above baseline: (0.2 - 0) / (10 - 5) = 0.04 per point
    private const float BelowBaselineStep = (BaselineScale - MinScale) / (CFSpecial.DefaultStatValue - CFSpecial.MinStatValue);
    private const float AboveBaselineStep = (MaxScale - BaselineScale) / (CFSpecial.MaxStatValue - CFSpecial.DefaultStatValue);

    public override void Initialize()
    {
        base.Initialize();

        // PVS scale - affects entity LOADING range
        SubscribeLocalEvent<CFSpecialComponent, GetEyePvsScaleEvent>(OnGetEyePvsScale);

        // Zoom reset - re-apply Perception-based zoom after any zoom reset
        SubscribeLocalEvent<CFSpecialComponent, CFZoomResetEvent>(OnZoomReset);

        // Power Armor: pilot's Perception affects armor's vision
        SubscribeLocalEvent<CFPowerArmorComponent, GetEyePvsScaleEvent>(OnGetEyePvsScalePowerArmor);
        SubscribeLocalEvent<CFPowerArmorComponent, CFZoomResetEvent>(OnZoomResetPowerArmor);
    }

    /// <summary>
    ///     Handles PVS scale calculation by applying Perception modifier.
    ///     PVS is 20% larger than zoom to prevent edge clipping.
    /// </summary>
    private void OnGetEyePvsScale(Entity<CFSpecialComponent> ent, ref GetEyePvsScaleEvent args)
    {
        var perception = Special.GetStat(ent.Owner, CFSpecialStatType.Perception);
        args.Scale += GetPvsScaleModifier(perception) + PvsExtraBuffer;
    }

    /// <summary>
    ///     Re-applies Perception-based zoom after zoom is reset to default.
    ///     Also sets MaxZoom to prevent CTRL+4 from zooming beyond Perception limits.
    /// </summary>
    private void OnZoomReset(Entity<CFSpecialComponent> ent, ref CFZoomResetEvent args)
    {
        var perception = Special.GetStat(ent.Owner, CFSpecialStatType.Perception);
        var modifier = GetPvsScaleModifier(perception);
        var zoom = Vector2.One + new Vector2(modifier, modifier);

        // Always set both MaxZoom and TargetZoom to match Perception
        // Must always set TargetZoom even when PER=5 (modifier=0) because
        // previous zoom value might be different (e.g., changing from PER 4 to PER 5)
        _contentEye.SetMaxZoom(ent.Owner, zoom);
        _contentEye.SetZoom(ent.Owner, zoom, ignoreLimits: true);
    }

    /// <summary>
    ///     Handles PVS scale for Power Armor using pilot's Perception.
    /// </summary>
    private void OnGetEyePvsScalePowerArmor(Entity<CFPowerArmorComponent> ent, ref GetEyePvsScaleEvent args)
    {
        var perception = Special.GetStat(ent.Owner, CFSpecialStatType.Perception);
        args.Scale += GetPvsScaleModifier(perception) + PvsExtraBuffer;
    }

    /// <summary>
    ///     Re-applies Perception-based zoom for Power Armor using pilot's stats.
    /// </summary>
    private void OnZoomResetPowerArmor(Entity<CFPowerArmorComponent> ent, ref CFZoomResetEvent args)
    {
        var perception = Special.GetStat(ent.Owner, CFSpecialStatType.Perception);
        var modifier = GetPvsScaleModifier(perception);
        var zoom = Vector2.One + new Vector2(modifier, modifier);

        _contentEye.SetMaxZoom(ent.Owner, zoom);
        _contentEye.SetZoom(ent.Owner, zoom, ignoreLimits: true);
    }

    /// <summary>
    ///     Calculates PVS scale modifier based on Perception.
    ///     Uses piecewise linear interpolation: 80% (PER 1) → 100% (PER 5) → 120% (PER 10)
    /// </summary>
    /// <param name="perception">Perception stat value (1-10)</param>
    /// <returns>Value to ADD to PVS scale (positive = more range, negative = less)</returns>
    public static float GetPvsScaleModifier(int perception)
    {
        perception = Math.Clamp(perception, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);

        // Piecewise linear: different slopes below and above baseline (PER 5)
        if (perception <= CFSpecial.DefaultStatValue)
            return BaselineScale + (perception - CFSpecial.DefaultStatValue) * BelowBaselineStep;
        else
            return BaselineScale + (perception - CFSpecial.DefaultStatValue) * AboveBaselineStep;
    }

    /// <summary>
    ///     Gets PVS modifier as percentage string for UI display.
    /// </summary>
    public static string GetPvsModifierDisplay(int perception)
    {
        var modifier = GetPvsScaleModifier(perception);
        var percentage = (1 + modifier) * 100;
        return $"{percentage:F0}%";
    }

    /// <summary>
    ///     Gets detection range in tiles based on Perception.
    ///     Detection range equals Perception value directly.
    /// </summary>
    /// <param name="perception">Perception stat value (1-10)</param>
    /// <returns>Detection range in tiles (1-10)</returns>
    public static int GetDetectionRange(int perception)
    {
        return Math.Clamp(perception, CFSpecial.MinStatValue, CFSpecial.MaxStatValue);
    }

    /// <summary>
    ///     Gets detection range as percentage string for UI display.
    ///     PER 5 = 100% (baseline), PER 1 = 20%, PER 10 = 200%
    /// </summary>
    /// <param name="perception">Perception stat value (1-10)</param>
    /// <returns>Percentage string (e.g., "100%")</returns>
    public static string GetDetectionRangeDisplay(int perception)
    {
        var range = GetDetectionRange(perception);
        var percentage = range * 20; // PER 1 = 20%, PER 5 = 100%, PER 10 = 200%
        return $"{percentage}%";
    }
}
