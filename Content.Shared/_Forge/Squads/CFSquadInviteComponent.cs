using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Squads;

/// <summary>
///     Temporary component added to a player who has a pending squad invite.
///     Prevents duplicate invites to the same player.
/// </summary>
/// <remarks>
///     Removed when invite is accepted, denied, times out (30s), or window is closed.
/// </remarks>
[RegisterComponent, NetworkedComponent]
[Access(typeof(CFSharedSquadSystem))]
public sealed partial class CFSquadInviteComponent : Component
{
    /// <summary>
    ///     EntityUid of the inviter (or squad if inviter already has one).
    /// </summary>
    [DataField]
    public EntityUid Inviter;

    /// <summary>
    ///     EntityUid of the squad being invited to (if inviter already has a squad).
    ///     Null if this invite will create a new squad.
    /// </summary>
    [DataField]
    public EntityUid? Squad;
}
