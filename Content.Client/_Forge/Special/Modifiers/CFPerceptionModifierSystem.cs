namespace Content.Client._Forge.Special.Modifiers;

/// <summary>
///     Client-side Perception modifier system.
///     Provides client-side handling for PVS scale modifications.
///     Actual PVS calculation is server-side, but EyeComponent state is synchronized.
/// </summary>
public sealed class CFPerceptionModifierSystem : Shared._Forge.Special.Modifiers.CFPerceptionModifierSystem
{
    // PVS scale modifications are handled by the base class
    // The actual visibility calculation happens server-side in PvsSystem
}
