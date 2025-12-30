using Content.Shared._Forge.Crafting.UI;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.XAML;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.Crafting.UI;

public sealed class CFDisassembleCard : PanelContainer
{
    [Dependency] private readonly IPrototypeManager _proto = null!;
    [Dependency] private readonly IEntityManager _entManager = null!;

    private readonly CFWorkbenchDisassembleEntry _entry;

    public event Action<CFWorkbenchDisassembleEntry>? OnSelected;

    public string EntryName => _entry.Name;

    public NetEntity EntryEntity => _entry.Entity;

    public CFDisassembleCard(CFWorkbenchDisassembleEntry entry)
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);

        _entry = entry;

        var itemNameLabel = FindControl<Label>("ItemNameLabel");
        var itemIcon = FindControl<TextureRect>("ItemIcon");
        var cardButton = FindControl<Button>("CardButton");

        itemNameLabel.Text = entry.Name;

        if (_proto.TryIndex(entry.Recipe, out var recipe) &&
            _proto.TryIndex(recipe.Result, out var resultProto))
        {
            var spriteSystem = _entManager.System<SpriteSystem>();
            itemIcon.Texture = spriteSystem.GetPrototypeIcon(resultProto).Default;
        }

        cardButton.OnPressed += _ => OnSelected?.Invoke(_entry);
    }
}
