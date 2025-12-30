using Content.Client._Forge.Crafting.UI;
using Content.Shared._Forge.Crafting.UI;
using Robust.Client.UserInterface;

namespace Content.Client._Forge.Crafting;

/// <summary>
/// BoundUserInterface for the Smelting Furnace.
/// Handles UI state updates and forwards user actions to the server.
/// </summary>
public sealed class CFSmeltingFurnaceBui : BoundUserInterface
{
    [Dependency] private readonly IEntityManager _entManager = null!;

    private CFSmeltingFurnaceWindow? _window;

    public CFSmeltingFurnaceBui(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
        IoCManager.InjectDependencies(this);
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<CFSmeltingFurnaceWindow>();

        if (_window == null)
            return;

        if (_entManager.TryGetComponent<MetaDataComponent>(Owner, out var meta))
            _window.Title = meta.EntityName;

        _window.OnToggle += OnTogglePressed;
        _window.OnInsertInput += OnInsertInputPressed;
        _window.OnInsertFuel += OnInsertFuelPressed;
        _window.OnRemoveFuel += OnRemoveFuelPressed;
        _window.OnCast += OnCastPressed;
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is CFSmeltingFurnaceUiState furnaceState)
            _window?.UpdateState(furnaceState);
    }

    private void OnTogglePressed()
    {
        SendMessage(new CFSmeltingToggleMessage());
    }

    private void OnInsertInputPressed()
    {
        SendMessage(new CFSmeltingInsertInputMessage());
    }

    private void OnInsertFuelPressed()
    {
        SendMessage(new CFSmeltingInsertFuelMessage());
    }

    private void OnRemoveFuelPressed(NetEntity entity)
    {
        SendMessage(new CFSmeltingRemoveFuelMessage(entity));
    }

    private void OnCastPressed(string recipeId)
    {
        SendMessage(new CFSmeltingCastMessage(recipeId));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && _window != null)
        {
            _window.OnToggle -= OnTogglePressed;
            _window.OnInsertInput -= OnInsertInputPressed;
            _window.OnInsertFuel -= OnInsertFuelPressed;
            _window.OnRemoveFuel -= OnRemoveFuelPressed;
            _window.OnCast -= OnCastPressed;

            _window.Cleanup();
            _window.Close();
        }
    }
}
