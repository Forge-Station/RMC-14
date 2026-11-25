using Content.Client._Forge.Special.UI;
using Content.Shared._Forge.Special;
using Content.Shared._Forge.Squads;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Forge.Special;

/// <summary>
///     BoundUserInterface for the SPECIAL character stats window.
///     Handles window creation, event wiring, and server communication.
/// </summary>
[UsedImplicitly]
public sealed class CFSpecialBui(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [ViewVariables]
    private CFSpecialWindow? _window;

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<CFSpecialWindow>();

        // Wire up stat change events
        _window.OnStatChanged += (stat, delta) =>
        {
            SendPredictedMessage(new CFSpecialStatChangeBuiMsg(stat, delta));
        };

        // Wire up confirm button
        _window.OnConfirm += stats =>
        {
            SendPredictedMessage(new CFSpecialConfirmBuiMsg(stats));
        };

        // Wire up squad events
        _window.OnSquadRename += name =>
        {
            SendPredictedMessage(new CFSquadRenameMessage(name));
        };

        _window.OnSquadSetCallsign += (target, callsign) =>
        {
            SendPredictedMessage(new CFSquadSetCallsignMessage(target, callsign));
        };

        _window.OnSquadKick += target =>
        {
            SendPredictedMessage(new CFSquadKickMessage(target));
        };

        _window.OnSquadLeave += () =>
        {
            SendPredictedMessage(new CFSquadLeaveMessage());
        };

        _window.OnSquadDisband += () =>
        {
            SendPredictedMessage(new CFSquadDisbandMessage());
        };

        Refresh();
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is CFSpecialBuiState specialState)
        {
            _window?.UpdateFromState(specialState);
        }
    }

    public void Refresh()
    {
        if (_window is not { IsOpen: true })
            return;

        if (!EntMan.TryGetComponent(Owner, out CFSpecialComponent? comp))
            return;

        // Build state from component for initial display
        // Server will send proper state via UpdateState
        _window.UpdateFromComponent(comp);
    }
}
