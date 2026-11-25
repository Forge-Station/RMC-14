using Content.Shared.StatusIcon;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Squads;

/// <summary>
///     Data for displaying a squad member in the roster.
///     Used by the Squad tab in the SPECIAL window.
/// </summary>
[Serializable, NetSerializable]
public sealed class CFSquadMemberData
{
    public NetEntity EntityNetId;
    public string Name = string.Empty;
    public string? Callsign;
    public bool IsLeader;
    public bool IsAlive;

    /// <summary>
    ///     Job icon prototype ID (from PrimaryFaction role).
    /// </summary>
    public ProtoId<StatusIcon.JobIconPrototype>? JobIcon;

    /// <summary>
    ///     Job title for tooltip display.
    /// </summary>
    public string? JobTitle;
}

#region BUI Messages

/// <summary>
///     Message from client to rename squad.
/// </summary>
[Serializable, NetSerializable]
public sealed class CFSquadRenameMessage : BoundUserInterfaceMessage
{
    public string NewName;

    public CFSquadRenameMessage(string newName)
    {
        NewName = newName;
    }
}

/// <summary>
///     Message from client to set a member's callsign.
/// </summary>
[Serializable, NetSerializable]
public sealed class CFSquadSetCallsignMessage : BoundUserInterfaceMessage
{
    public NetEntity Target;
    public string Callsign;

    public CFSquadSetCallsignMessage(NetEntity target, string callsign)
    {
        Target = target;
        Callsign = callsign;
    }
}

/// <summary>
///     Message from client to kick a member.
/// </summary>
[Serializable, NetSerializable]
public sealed class CFSquadKickMessage : BoundUserInterfaceMessage
{
    public NetEntity Target;

    public CFSquadKickMessage(NetEntity target)
    {
        Target = target;
    }
}

/// <summary>
///     Message from client to leave squad (non-leaders only).
/// </summary>
[Serializable, NetSerializable]
public sealed class CFSquadLeaveMessage : BoundUserInterfaceMessage
{
}

/// <summary>
///     Message from client to disband squad (leaders only).
/// </summary>
[Serializable, NetSerializable]
public sealed class CFSquadDisbandMessage : BoundUserInterfaceMessage
{
}

#endregion
