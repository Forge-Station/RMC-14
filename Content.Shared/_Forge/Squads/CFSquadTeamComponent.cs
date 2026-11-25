using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Content.Shared._Forge.Factions;

namespace Content.Shared._Forge.Squads;

/// <summary>
///     Component representing a player-created squad entity.
///     Stores squad roster, name, callsign assignments, and Charisma-based squad points.
/// </summary>
/// <remarks>
///     Squad entities are created at runtime when a leader invites
///     the first member and they accept. Squad capacity is determined by
///     leader's Command stat (from Charisma), and each member has a Cohesion cost.
///     Squad is disbanded when leader dies/disconnects or only 1 member remains.
/// </remarks>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(CFSharedSquadSystem))]
public sealed partial class CFSquadTeamComponent : Component
{
    /// <summary>
    ///     Squad name (max 24 characters, leader-editable).
    ///     Defaults to "{LeaderName}'s Squad".
    /// </summary>
    [DataField, AutoNetworkedField]
    public string Name = string.Empty;

    /// <summary>
    ///     EntityUid of the squad leader.
    ///     Leader cannot leave, only disband.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid Leader;

    /// <summary>
    ///     Set of all squad member EntityUids (includes leader).
    ///     Max 10 members.
    /// </summary>
    [DataField, AutoNetworkedField]
    public HashSet<EntityUid> Members = new();

    /// <summary>
    ///     Member callsigns (max 16 characters per callsign).
    ///     Key: EntityUid, Value: Callsign string.
    /// </summary>
    [DataField, AutoNetworkedField]
    public Dictionary<EntityUid, string> Callsigns = new();

    /// <summary>
    ///     Faction requirement for squad membership.
    ///     Set on squad creation from leader's faction, cannot change.
    /// </summary>
    [DataField, AutoNetworkedField]
    public ProtoId<CFPrimaryFactionPrototype>? Faction;

    /// <summary>
    ///     Max squad size (default: 10). Deprecated - use MaxSquadPoints instead.
    /// </summary>
    [DataField]
    public int MaxMembers = 10;

    /// <summary>
    ///     Maximum squad points available (from leader's Command stat).
    ///     Set on squad creation based on leader's Charisma.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int MaxSquadPoints;

    /// <summary>
    ///     Current used squad points (sum of all member Cohesion costs).
    ///     Increases when members join, decreases when they leave.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int UsedSquadPoints;
}
