using Content.Server.EUI;
using Content.Shared.Eui;
using Content.Shared._Forge.Squads;

namespace Content.Server._Forge.Squads;

/// <summary>
///     Server-side EUI for squad invite popup.
///     Handles Accept/Deny responses from the client.
/// </summary>
public sealed class CFSquadInviteEui : BaseEui
{
    private readonly EntityUid _target;
    private readonly EntityUid _inviter;
    private readonly EntityUid? _existingSquad;
    private readonly CFSquadSystem _squadSystem;
    private readonly string _inviterName;
    private readonly string _squadName;

    /// <summary>
    ///     Creates a new squad invite EUI.
    /// </summary>
    /// <param name="target">The player being invited.</param>
    /// <param name="inviter">The player who sent the invite.</param>
    /// <param name="existingSquad">The squad to join (null if creating new squad).</param>
    /// <param name="squadSystem">Reference to the squad system.</param>
    /// <param name="inviterName">Display name of the inviter.</param>
    /// <param name="squadName">Name of the squad being joined/created.</param>
    public CFSquadInviteEui(
        EntityUid target,
        EntityUid inviter,
        EntityUid? existingSquad,
        CFSquadSystem squadSystem,
        string inviterName,
        string squadName)
    {
        _target = target;
        _inviter = inviter;
        _existingSquad = existingSquad;
        _squadSystem = squadSystem;
        _inviterName = inviterName;
        _squadName = squadName;
    }

    public override void Opened()
    {
        base.Opened();
        StateDirty();
    }

    public override EuiStateBase GetNewState()
    {
        return new CFSquadInviteEuiState(_inviterName, _squadName);
    }

    public override void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);

        if (msg is not CFSquadInviteChoiceMessage choice)
        {
            Close();
            return;
        }

        if (choice.Button == CFSquadInviteButton.Accept)
        {
            // Clear pending invite BEFORE validation, otherwise CanInvite() will fail
            _squadSystem.ClearPendingInvite(_target);
            _squadSystem.AcceptInvite(_inviter, _target, _existingSquad);
        }

        Close();
    }

    public override void Closed()
    {
        base.Closed();

        // Remove pending invite component when EUI closes (timeout, deny, or accept)
        _squadSystem.ClearPendingInvite(_target);
    }
}
