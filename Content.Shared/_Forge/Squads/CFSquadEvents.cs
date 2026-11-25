using Robust.Shared.Prototypes;
using Content.Shared._Forge.Factions;

namespace Content.Shared._Forge.Squads;

/// <summary>
///     Reasons for squad disbandment.
/// </summary>
public enum CFSquadDisbandReason
{
    /// <summary>Leader died.</summary>
    LeaderDeath,
    /// <summary>Leader disconnected/left the game.</summary>
    LeaderDisconnect,
    /// <summary>Leader manually disbanded the squad.</summary>
    ManualDisband,
    /// <summary>Only one member remaining (auto-disband).</summary>
    OnlyOneRemaining
}

/// <summary>
///     Raised when a new squad is created.
/// </summary>
/// <param name="Squad">The newly created squad entity.</param>
/// <param name="Leader">The squad leader entity.</param>
/// <param name="Faction">The faction of the squad.</param>
[ByRefEvent]
public readonly record struct CFSquadCreatedEvent(
    EntityUid Squad,
    EntityUid Leader,
    ProtoId<CFPrimaryFactionPrototype>? Faction);

/// <summary>
///     Raised when a squad is disbanded.
/// </summary>
/// <param name="Squad">The squad entity being disbanded.</param>
/// <param name="Leader">The squad leader (may be invalid if leader deleted).</param>
/// <param name="Reason">Why the squad was disbanded.</param>
[ByRefEvent]
public readonly record struct CFSquadDisbandedEvent(
    EntityUid Squad,
    EntityUid? Leader,
    CFSquadDisbandReason Reason);

/// <summary>
///     Raised when a member joins a squad (after accepting invite).
/// </summary>
/// <param name="Squad">The squad entity.</param>
/// <param name="Member">The new member entity.</param>
[ByRefEvent]
public readonly record struct CFSquadMemberJoinedEvent(
    EntityUid Squad,
    EntityUid Member);

/// <summary>
///     Raised when a member voluntarily leaves a squad.
/// </summary>
/// <param name="Squad">The squad entity.</param>
/// <param name="Member">The member who left.</param>
[ByRefEvent]
public readonly record struct CFSquadMemberLeftEvent(
    EntityUid Squad,
    EntityUid Member);

/// <summary>
///     Raised when a member is kicked from a squad.
/// </summary>
/// <param name="Squad">The squad entity.</param>
/// <param name="Member">The kicked member.</param>
/// <param name="KickedBy">The entity who kicked them (usually leader).</param>
[ByRefEvent]
public readonly record struct CFSquadMemberKickedEvent(
    EntityUid Squad,
    EntityUid Member,
    EntityUid KickedBy);

/// <summary>
///     Raised when a squad is renamed.
/// </summary>
/// <param name="Squad">The squad entity.</param>
/// <param name="OldName">Previous squad name.</param>
/// <param name="NewName">New squad name.</param>
/// <param name="RenamedBy">Entity who renamed it (usually leader).</param>
[ByRefEvent]
public readonly record struct CFSquadRenamedEvent(
    EntityUid Squad,
    string OldName,
    string NewName,
    EntityUid RenamedBy);

/// <summary>
///     Raised when a member's callsign is changed.
/// </summary>
/// <param name="Squad">The squad entity.</param>
/// <param name="Member">The member whose callsign changed.</param>
/// <param name="OldCallsign">Previous callsign (null if not set).</param>
/// <param name="NewCallsign">New callsign.</param>
/// <param name="ChangedBy">Entity who changed it (usually leader).</param>
[ByRefEvent]
public readonly record struct CFSquadCallsignChangedEvent(
    EntityUid Squad,
    EntityUid Member,
    string? OldCallsign,
    string NewCallsign,
    EntityUid ChangedBy);

/// <summary>
///     Raised on squad members when squad state changes and UI needs updating.
///     Used by CFSpecialSystem to refresh the SPECIAL window's squad tab.
/// </summary>
/// <param name="Squad">The squad entity that was modified.</param>
[ByRefEvent]
public record struct CFSquadUIUpdateNeededEvent(EntityUid Squad);
