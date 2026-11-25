using Content.Client.Eui;
using Content.Shared._Forge.Squads;
using Content.Shared.Eui;
using JetBrains.Annotations;
using Robust.Client.Graphics;

namespace Content.Client._Forge.Squads;

/// <summary>
///     Client-side EUI for squad invite popup.
///     Displays invite window and sends Accept/Deny response to server.
/// </summary>
[UsedImplicitly]
public sealed class CFSquadInviteEui : BaseEui
{
    private readonly CFSquadInviteWindow _window;

    public CFSquadInviteEui()
    {
        _window = new CFSquadInviteWindow();

        _window.DenyButton.OnPressed += _ =>
        {
            SendMessage(new CFSquadInviteChoiceMessage(CFSquadInviteButton.Deny));
            _window.Close();
        };

        _window.AcceptButton.OnPressed += _ =>
        {
            SendMessage(new CFSquadInviteChoiceMessage(CFSquadInviteButton.Accept));
            _window.Close();
        };

        _window.OnClose += () =>
        {
            SendMessage(new CFSquadInviteChoiceMessage(CFSquadInviteButton.Deny));
        };
    }

    public override void HandleState(EuiStateBase state)
    {
        base.HandleState(state);

        if (state is CFSquadInviteEuiState inviteState)
        {
            _window.UpdateState(inviteState.InviterName, inviteState.SquadName);
        }
    }

    public override void Opened()
    {
        IoCManager.Resolve<IClyde>().RequestWindowAttention();
        _window.OpenCentered();
    }

    public override void Closed()
    {
        _window.Close();
    }
}
