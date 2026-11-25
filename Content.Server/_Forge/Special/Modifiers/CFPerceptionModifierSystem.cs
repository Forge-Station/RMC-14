namespace Content.Server._Forge.Special.Modifiers;

/// <summary>
///     Server-side Perception modifier system.
///     PVS scale modifications are handled by the shared base class.
///     The actual PVS calculation happens server-side in PvsSystem.
/// </summary>
public sealed class CFPerceptionModifierSystem : Shared._Forge.Special.Modifiers.CFPerceptionModifierSystem
{
    // All Perception modifiers (PVS scale) are handled by the base class
    // No server-only events needed for Perception
}
