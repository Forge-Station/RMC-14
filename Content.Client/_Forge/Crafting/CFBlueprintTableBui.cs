using Content.Client._Forge.Crafting.UI;
using Content.Shared._Forge.Crafting.UI;
using Robust.Client.UserInterface;

namespace Content.Client._Forge.Crafting;

public sealed class CFBlueprintTableBui : BoundUserInterface
{
    [Dependency] private readonly IEntityManager _entManager = null!;

    private CFBlueprintTableWindow? _window;

    public CFBlueprintTableBui(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
        IoCManager.InjectDependencies(this);
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<CFBlueprintTableWindow>();

        if (_window == null)
        {
            return;
        }

        if (_entManager.TryGetComponent<MetaDataComponent>(Owner, out var meta))
        {
            _window.Title = meta.EntityName;
        }

        _window.OnSelectOperation += OnSelectOperation;
        _window.OnExecuteOperation += OnExecuteOperation;
        _window.OnInsertRequest += OnInsertRequest;
        _window.OnRemoveRequest += OnRemoveRequest;
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is CFBlueprintTableUiState tableState)
        {
            _window?.UpdateState(tableState);
        }
    }

    private void OnSelectOperation(CFBlueprintTableOperation operation)
    {
        SendMessage(new CFBlueprintTableSelectOperationMessage(operation));
    }

    private void OnExecuteOperation(CFBlueprintTableOperation operation)
    {
        SendMessage(new CFBlueprintTableExecuteOperationMessage(operation));
    }

    private void OnInsertRequest(bool intoStorage)
    {
        SendMessage(new CFBlueprintTableInsertMessage(intoStorage));
    }

    private void OnRemoveRequest(NetEntity entity, bool fromStorage)
    {
        SendMessage(new CFBlueprintTableRemoveMessage(entity, fromStorage));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && _window != null)
        {
            _window.OnSelectOperation -= OnSelectOperation;
            _window.OnExecuteOperation -= OnExecuteOperation;
            _window.OnInsertRequest -= OnInsertRequest;
            _window.OnRemoveRequest -= OnRemoveRequest;
            _window.Close();
        }
    }
}
