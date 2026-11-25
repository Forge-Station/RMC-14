using Content.Shared.Mobs;
using Robust.Shared.GameObjects;

namespace Content.Shared._Forge.Mobs;

/// <summary>
///     Event raised to collect HP threshold modifiers from multiple sources.
///     Follows the GetFireProtectionEvent pattern - multiple handlers multiply the value.
/// </summary>
/// <remarks>
///     Used by systems like Endurance (SPECIAL stat), perks, buffs, and equipment
///     to modify mob HP thresholds. Base values are read from EntityPrototype.
/// </remarks>
[ByRefEvent]
public record struct CFGetMobThresholdModifierEvent(MobState TargetState)
{
    /// <summary>
    ///     The mob state being queried (Critical, Dead, etc.)
    /// </summary>
    public readonly MobState TargetState = TargetState;

    /// <summary>
    ///     Combined multiplier from all sources. Starts at 1.0.
    ///     Each handler multiplies this value by their contribution.
    /// </summary>
    public float Multiplier = 1f;
}
