using Content.Client.Stylesheets;
using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared._Forge.Crafting.UI;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.XAML;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.Crafting.UI;

public sealed class CFRecipeCard : PanelContainer
{
    [Dependency] private readonly IPrototypeManager _proto = null!;
    [Dependency] private readonly IEntityManager _entManager = null!;

    private readonly TextureRect _itemIcon;
    private readonly Label _itemNameLabel;

    private CFWorkbenchRecipeEntry _entry;

    public event Action<CFWorkbenchRecipeEntry>? OnSelected;

    public ProtoId<CFCraftingPrototype> RecipeId => _entry.ProtoId;

    public string ResultName { get; private set; }

    public ProtoId<CFRecipeCategoryPrototype>? Category { get; }

    public CFRecipeCard(CFWorkbenchRecipeEntry entry, CFCraftingPrototype recipe)
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);

        _entry = entry;
        Category = recipe.Category;

        _itemIcon = FindControl<TextureRect>("ItemIcon");
        _itemNameLabel = FindControl<Label>("ItemNameLabel");
        var categoryLabel = FindControl<Label>("CategoryLabel");
        var cardButton = FindControl<Button>("CardButton");

        if (_proto.TryIndex(recipe.Result, out var resultProto))
        {
            var spriteSystem = _entManager.System<SpriteSystem>();
            _itemIcon.Texture = spriteSystem.GetPrototypeIcon(resultProto).Default;

            var countSuffix = recipe.ResultCount > 1 ? $" x{recipe.ResultCount}" : string.Empty;
            ResultName = resultProto.Name;
            _itemNameLabel.Text = ResultName + countSuffix;
        }
        else
        {
            ResultName = Loc.GetString("cf-recipe-unknown-name");
            _itemNameLabel.Text = ResultName;
        }

        if (recipe.Category.HasValue && _proto.TryIndex(recipe.Category.Value, out var category))
        {
            categoryLabel.Text = Loc.GetString(category.Name);
            categoryLabel.Visible = true;
        }
        else
        {
            categoryLabel.Visible = false;
        }

        UpdateCraftableState(_entry.Craftable);

        cardButton.OnPressed += _ => OnSelected?.Invoke(_entry);
    }

    public void UpdateEntry(CFWorkbenchRecipeEntry newEntry)
    {
        _entry = newEntry;
        UpdateCraftableState(newEntry.Craftable);
    }

    private void UpdateCraftableState(bool craftable)
    {
        var color = craftable ? Color.White : StyleNano.DisabledFore;
        _itemNameLabel.Modulate = color;
        _itemIcon.Modulate = color;
    }
}
