using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Factions;

/// <summary>
///     Component that marks an entity as a faction terminal.
///     When interacted with, opens a UI showing faction information
///     based on the player's primary faction.
/// </summary>
[RegisterComponent, NetworkedComponent]
[Access(typeof(CFSharedPrimaryFactionSystem))]
public sealed partial class CFFactionTerminalComponent : Component
{
    // No additional data needed - the terminal displays data
    // based on who interacts with it, not stored state.
}
