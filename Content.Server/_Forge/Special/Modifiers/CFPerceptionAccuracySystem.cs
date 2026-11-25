namespace Content.Server._Forge.Special.Modifiers;

/// <summary>
///     Server-side Perception accuracy modifier system.
///     GunRefreshModifiersEvent is a shared event, but server-side prediction may be relevant.
/// </summary>
public sealed class CFPerceptionAccuracySystem : Shared._Forge.Special.Modifiers.CFPerceptionAccuracySystem
{
    // GunRefreshModifiersEvent handling is in the shared base class
    // Server may need additional handling for specific server-only events in the future
}
