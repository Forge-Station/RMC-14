using Content.Client._Forge.Crafting.UI;
using Content.Shared._Forge.Crafting.UI;
using Robust.Client.UserInterface;

namespace Content.Client._Forge.Crafting;

/// <summary>
/// BoundUserInterface for the Recycler Workbench.
/// Handles UI state updates and forwards user actions to the server.
/// </summary>
public sealed class CFRecyclerWorkbenchBui : BoundUserInterface
{
    [Dependency] private readonly IEntityManager _entManager = null!;

    private CFRecyclerWorkbenchWindow? _window;

    public CFRecyclerWorkbenchBui(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
        IoCManager.InjectDependencies(this);
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<CFRecyclerWorkbenchWindow>();

        if (_window == null)
            return;

        if (_entManager.TryGetComponent<MetaDataComponent>(Owner, out var meta))
            _window.Title = meta.EntityName;

        // Subscribe to window events
        _window.OnInsert += OnInsertPressed;
        _window.OnRemoveInput += OnRemoveInputPressed;
        _window.OnExtractAll += OnExtractAllPressed;
        _window.OnDisassemble += OnDisassemblePressed;
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is CFRecyclerWorkbenchUiState recyclerState)
            _window?.UpdateState(recyclerState);
    }

    private void OnInsertPressed()
    {
        SendMessage(new CFRecyclerInsertMessage());
    }

    private void OnRemoveInputPressed(NetEntity entity)
    {
        SendMessage(new CFRecyclerRemoveInputMessage(entity));
    }

    private void OnExtractAllPressed()
    {
        SendMessage(new CFRecyclerExtractAllMessage());
    }

    private void OnDisassemblePressed()
    {
        SendMessage(new CFRecyclerDisassembleMessage());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && _window != null)
        {
            _window.OnInsert -= OnInsertPressed;
            _window.OnRemoveInput -= OnRemoveInputPressed;
            _window.OnExtractAll -= OnExtractAllPressed;
            _window.OnDisassemble -= OnDisassemblePressed;
            _window.Close();
        }
    }
}
