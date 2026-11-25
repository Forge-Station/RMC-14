using Content.Shared.Eui;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Squads;

/// <summary>
///     Button choices for squad invite EUI.
/// </summary>
[Serializable, NetSerializable]
public enum CFSquadInviteButton
{
    Deny,
    Accept
}

/// <summary>
///     Message sent from client when user clicks Accept or Deny.
/// </summary>
[Serializable, NetSerializable]
public sealed class CFSquadInviteChoiceMessage : EuiMessageBase
{
    public CFSquadInviteButton Button;

    public CFSquadInviteChoiceMessage(CFSquadInviteButton button)
    {
        Button = button;
    }
}

/// <summary>
///     State sent from server to client for invite EUI.
/// </summary>
[Serializable, NetSerializable]
public sealed class CFSquadInviteEuiState : EuiStateBase
{
    /// <summary>Name of the player who sent the invite.</summary>
    public string InviterName;

    /// <summary>Name of the squad (or "[InviterName]'s Squad" if new).</summary>
    public string SquadName;

    public CFSquadInviteEuiState(string inviterName, string squadName)
    {
        InviterName = inviterName;
        SquadName = squadName;
    }
}
