using Content.Client._Forge.Factions.UI;
using Content.Shared._Forge.Factions;
using Robust.Client.UserInterface;

namespace Content.Client._Forge.Factions;

/// <summary>
///     Client BoundUserInterface for faction terminal.
///     Displays faction member list and global relations.
/// </summary>
public sealed class CFFactionTerminalBui : BoundUserInterface
{
    private CFFactionTerminalWindow? _window;

    public CFFactionTerminalBui(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<CFFactionTerminalWindow>();
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is CFFactionTerminalState terminalState)
        {
            _window?.UpdateState(terminalState);
        }
    }

    protected override void ReceiveMessage(BoundUserInterfaceMessage message)
    {
        base.ReceiveMessage(message);

        // Handle per-player state message (sent via ServerSendUiMessage)
        if (message is CFFactionTerminalStateMessage stateMessage)
        {
            _window?.UpdateState(stateMessage.State);
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _window?.Close();
        }
    }
}
