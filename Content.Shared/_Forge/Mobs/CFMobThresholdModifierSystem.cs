using Content.Shared.FixedPoint;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Mobs;

/// <summary>
///     Shared base system for applying HP threshold modifiers from multiple sources.
///     Reads base values from EntityPrototype, applies event-collected multipliers.
/// </summary>
/// <remarks>
///     This system provides the infrastructure for event-based HP modification.
///     Actual modifier logic (Endurance, perks, etc.) subscribes to CFGetMobThresholdModifierEvent.
/// </remarks>
public abstract class CFMobThresholdModifierSystem : EntitySystem
{
    [Dependency] private readonly IComponentFactory _compFactory = default!;

    /// <summary>
    ///     Gets base HP threshold from entity's prototype definition.
    ///     Returns the original value before any runtime modifications.
    /// </summary>
    /// <param name="uid">The entity to query.</param>
    /// <param name="state">The mob state to get threshold for (Critical, Dead, etc.)</param>
    /// <returns>Base threshold from prototype, or null if not found.</returns>
    public FixedPoint2? GetBaseThreshold(EntityUid uid, MobState state)
    {
        var meta = MetaData(uid);
        if (meta.EntityPrototype is not { } proto)
            return null;

        if (!proto.TryGetComponent(out MobThresholdsComponent? baseThresholds, _compFactory))
            return null;

        foreach (var (threshold, mobState) in baseThresholds.Thresholds)
        {
            if (mobState == state)
                return threshold;
        }

        return null;
    }

    /// <summary>
    ///     Calculates final threshold with all modifiers applied.
    ///     Raises CFGetMobThresholdModifierEvent to collect multipliers from all sources.
    /// </summary>
    /// <param name="uid">The entity to calculate threshold for.</param>
    /// <param name="state">The mob state to get threshold for (Critical, Dead, etc.)</param>
    /// <returns>Modified threshold (base × all multipliers), or null if base not found.</returns>
    public FixedPoint2? GetModifiedThreshold(EntityUid uid, MobState state)
    {
        var baseThreshold = GetBaseThreshold(uid, state);
        if (baseThreshold == null)
            return null;

        var ev = new CFGetMobThresholdModifierEvent(state);
        RaiseLocalEvent(uid, ref ev);

        return baseThreshold.Value * ev.Multiplier;
    }
}
