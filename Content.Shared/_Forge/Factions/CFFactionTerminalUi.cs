using Content.Shared.StatusIcon;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Factions;

/// <summary>
///     UI key for faction terminal BUI.
/// </summary>
[Serializable, NetSerializable]
public enum CFFactionTerminalUiKey : byte
{
    Key
}

/// <summary>
///     Data for displaying a faction member in the terminal UI.
/// </summary>
[Serializable, NetSerializable]
public sealed class CFFactionMemberData
{
    /// <summary>
    ///     Character name.
    /// </summary>
    public string Name = string.Empty;

    /// <summary>
    ///     Job title/rank (may be null if unknown).
    ///     Used for tooltip when hovering over job icon.
    /// </summary>
    public string? JobTitle;

    /// <summary>
    ///     Job icon prototype ID for displaying job icon.
    ///     May be null if job has no icon.
    /// </summary>
    public ProtoId<JobIconPrototype>? JobIcon;

    /// <summary>
    ///     Personal reputation within own faction (-100 to +100).
    /// </summary>
    public int Reputation;

    /// <summary>
    ///     Reputation level (Vilified to Legendary).
    /// </summary>
    public CFReputationLevel Level;
}

/// <summary>
///     Data for displaying faction-to-faction relations in the terminal UI.
/// </summary>
[Serializable, NetSerializable]
public sealed class CFFactionRelationData
{
    /// <summary>
    ///     Target faction ID.
    /// </summary>
    public ProtoId<CFPrimaryFactionPrototype> FactionId;

    /// <summary>
    ///     Localized faction name.
    /// </summary>
    public string FactionName = string.Empty;

    /// <summary>
    ///     Global reputation with this faction (-1000 to +1000).
    /// </summary>
    public int Reputation;
}

/// <summary>
///     Data for displaying a squad in the faction terminal SQUADS tab.
/// </summary>
[Serializable, NetSerializable]
public sealed class CFFactionSquadData
{
    /// <summary>
    ///     Squad name.
    /// </summary>
    public string Name = string.Empty;

    /// <summary>
    ///     Current member count.
    /// </summary>
    public int MemberCount;

    /// <summary>
    ///     List of squad members for icon display.
    ///     Leader is always first in the list.
    /// </summary>
    public List<CFFactionSquadMemberIconData> Members = new();
}

/// <summary>
///     Minimal member data for displaying job icon in squad row.
/// </summary>
[Serializable, NetSerializable]
public sealed class CFFactionSquadMemberIconData
{
    /// <summary>
    ///     Character name (for tooltip).
    /// </summary>
    public string Name = string.Empty;

    /// <summary>
    ///     Job title (for tooltip).
    /// </summary>
    public string? JobTitle;

    /// <summary>
    ///     Job icon prototype ID.
    /// </summary>
    public ProtoId<JobIconPrototype>? JobIcon;

    /// <summary>
    ///     Whether this member is the squad leader.
    /// </summary>
    public bool IsLeader;
}

/// <summary>
///     BUI state for faction terminal.
/// </summary>
[Serializable, NetSerializable]
public sealed class CFFactionTerminalState : BoundUserInterfaceState
{
    /// <summary>
    ///     Whether the player has a faction.
    /// </summary>
    public bool HasFaction;

    /// <summary>
    ///     Player's faction name (localized).
    /// </summary>
    public string? PlayerFactionName;

    /// <summary>
    ///     List of faction members with their reputation.
    ///     Sorted by reputation descending.
    /// </summary>
    public List<CFFactionMemberData> Members = new();

    /// <summary>
    ///     List of global faction relations.
    ///     Sorted alphabetically by faction name.
    /// </summary>
    public List<CFFactionRelationData> Relations = new();

    /// <summary>
    ///     List of active squads in the player's faction.
    ///     Used for SQUADS tab display.
    /// </summary>
    public List<CFFactionSquadData> Squads = new();
}

/// <summary>
///     BUI message for sending per-player faction terminal state.
///     Used instead of BoundUserInterfaceState to support per-actor delivery.
/// </summary>
[Serializable, NetSerializable]
public sealed class CFFactionTerminalStateMessage : BoundUserInterfaceMessage
{
    public CFFactionTerminalState State;

    public CFFactionTerminalStateMessage(CFFactionTerminalState state)
    {
        State = state;
    }
}
