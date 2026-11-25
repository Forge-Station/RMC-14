using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;

namespace Content.Server._Forge.Mobs;

/// <summary>
///     Server-side implementation of the mob threshold modifier system.
///     Applies HP threshold modifications from all event sources.
/// </summary>
public sealed class CFMobThresholdModifierSystem : Shared._Forge.Mobs.CFMobThresholdModifierSystem
{
    [Dependency] private readonly MobThresholdSystem _mobThreshold = default!;

    /// <summary>
    ///     Recalculates and applies HP thresholds for an entity.
    ///     Reads base values from prototype, applies all modifier events, sets final values.
    /// </summary>
    /// <param name="uid">The entity to update thresholds for.</param>
    public void UpdateThresholds(EntityUid uid)
    {
        if (!TryComp<MobThresholdsComponent>(uid, out var thresholds))
            return;

        // Get modified thresholds (base × all modifiers from events)
        var newCritical = GetModifiedThreshold(uid, MobState.Critical);
        var newDead = GetModifiedThreshold(uid, MobState.Dead);

        if (newCritical != null)
            _mobThreshold.SetMobStateThreshold(uid, newCritical.Value, MobState.Critical, thresholds);

        if (newDead != null)
            _mobThreshold.SetMobStateThreshold(uid, newDead.Value, MobState.Dead, thresholds);
    }
}
