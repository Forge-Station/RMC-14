using Content.Shared.StatusIcon;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Factions;

/// <summary>
///     Component for entities that belong to a PrimaryFaction.
///     Stores the entity's personal reputation with all factions.
/// </summary>
/// <remarks>
///     PrimaryFaction is immutable once assigned (IsLocked = true).
///     Personal reputation is per-entity, per-faction, ranging from -100 to +100.
/// </remarks>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(CFSharedPrimaryFactionSystem))]
public sealed partial class CFPrimaryFactionMemberComponent : Component
{
    /// <summary>
    ///     The entity's primary faction. Immutable after assignment.
    ///     Defaults to CFNeutralFaction if not specified.
    /// </summary>
    [DataField, AutoNetworkedField]
    public ProtoId<CFPrimaryFactionPrototype> PrimaryFaction = "CFNeutralFaction";

    /// <summary>
    ///     Whether the primary faction has been locked (cannot change).
    ///     Set to true on ComponentStartup.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool IsLocked;

    /// <summary>
    ///     Personal reputation with each faction.
    ///     Key: Faction ID, Value: reputation (-100 to +100).
    /// </summary>
    /// <remarks>
    ///     Initialized on ComponentStartup with:
    ///     - Own faction = OwnFactionStartingReputation (default: 50)
    ///     - Other factions = OtherFactionStartingReputation (default: 0)
    /// </remarks>
    [DataField, AutoNetworkedField]
    public Dictionary<ProtoId<CFPrimaryFactionPrototype>, int> Reputation = new();

    /// <summary>
    ///     Configuration prototype for reputation values.
    /// </summary>
    [DataField]
    public ProtoId<CFReputationConfigPrototype> ConfigId = "CFDefaultReputationConfig";

    /// <summary>
    ///     Job title for display in faction terminal.
    ///     Set at player spawn time.
    /// </summary>
    [DataField, AutoNetworkedField]
    public string? JobTitle;

    /// <summary>
    ///     Job icon for display in faction terminal.
    ///     Set at player spawn time.
    /// </summary>
    [DataField, AutoNetworkedField]
    public ProtoId<JobIconPrototype>? JobIcon;
}
