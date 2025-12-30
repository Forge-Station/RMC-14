using Content.Client._Forge.Crafting.UI;
using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared._Forge.Crafting.UI;
using Robust.Client.UserInterface;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.Crafting;

/// <summary>
/// Client BoundUserInterface for workbench crafting.
/// Manages the workbench window lifecycle and message passing.
/// </summary>
public sealed class CFWorkbenchBui : BoundUserInterface
{
    [Dependency] private readonly IEntityManager _entManager = null!;

    private CFWorkbenchWindow? _window;

    public CFWorkbenchBui(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
        IoCManager.InjectDependencies(this);
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<CFWorkbenchWindow>();

        if (_window == null)
        {
            return;
        }

        // Set the window title to the workbench entity name
        if (_entManager.TryGetComponent<MetaDataComponent>(Owner, out var meta))
        {
            _window.SetWorkbenchName(meta.EntityName);
        }

        _window.OnCraftRequest += OnCraftRequest;
        _window.OnSelectRecipeRequest += OnSelectRecipeRequest;
        _window.OnDisassembleRequest += OnDisassembleRequest;
        _window.OnInsertRequest += OnInsertRequest;
        _window.OnRemoveRequest += OnRemoveRequest;
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is CFWorkbenchUiState workbenchState)
        {
            _window?.UpdateState(workbenchState);
        }
    }

    private void OnSelectRecipeRequest(ProtoId<CFCraftingPrototype> recipeId)
    {
        SendMessage(new CFWorkbenchSelectRecipeMessage(recipeId));
    }

    private void OnCraftRequest(CFWorkbenchRecipeEntry entry)
    {
        SendMessage(new CFWorkbenchCraftMessage(entry.ProtoId));
    }

    private void OnDisassembleRequest(CFWorkbenchDisassembleEntry entry)
    {
        SendMessage(new CFWorkbenchDisassembleMessage(entry.Recipe, entry.Entity));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && _window != null)
        {
            _window.OnCraftRequest -= OnCraftRequest;
            _window.OnSelectRecipeRequest -= OnSelectRecipeRequest;
            _window.OnDisassembleRequest -= OnDisassembleRequest;
            _window.OnInsertRequest -= OnInsertRequest;
            _window.OnRemoveRequest -= OnRemoveRequest;
            _window.Close();
        }
    }

    private void OnInsertRequest(bool toRecipes)
    {
        SendMessage(new CFWorkbenchInsertMessage(toRecipes));
    }

    private void OnRemoveRequest(NetEntity entity, bool fromRecipes)
    {
        SendMessage(new CFWorkbenchRemoveMessage(entity, fromRecipes));
    }
}
