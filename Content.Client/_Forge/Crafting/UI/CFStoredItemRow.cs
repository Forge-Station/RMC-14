using Content.Shared._Forge.Crafting.UI;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.Crafting.UI;

public sealed class CFStoredItemRow : BoxContainer
{
    [Dependency] private readonly IEntityManager _entManager = null!;
    [Dependency] private readonly IPrototypeManager _proto = null!;

    private readonly Label _label;
    private readonly Button _removeButton;
    private readonly bool _isRecipe;

    private CFWorkbenchStoredEntry _entry;

    public NetEntity EntityId => _entry.Entity;

    public event Action<NetEntity, bool>? OnRemoveRequest;

    public CFStoredItemRow(CFWorkbenchStoredEntry entry, bool isRecipe)
    {
        IoCManager.InjectDependencies(this);

        _entry = entry;
        _isRecipe = isRecipe;

        Orientation = LayoutOrientation.Horizontal;
        Margin = new Thickness(0, 1, 0, 1);
        HorizontalExpand = true;

        CreateIcon(entry);

        _label = new Label
        {
            VerticalAlignment = VAlignment.Center,
            HorizontalExpand = true,
            Margin = new Thickness(4, 0, 4, 0)
        };
        AddChild(_label);

        _removeButton = new Button
        {
            Text = "X",
            MinWidth = 28,
            MinHeight = 24
        };
        _removeButton.OnPressed += _ => OnRemoveRequest?.Invoke(_entry.Entity, _isRecipe);
        AddChild(_removeButton);

        UpdateLabelAndButton();
    }

    private void CreateIcon(CFWorkbenchStoredEntry entry)
    {
        var hasEntity = _entManager.TryGetEntity(entry.Entity, out var entity);

        if (hasEntity)
        {
            var icon = new SpriteView
            {
                SetSize = new System.Numerics.Vector2(24, 24),
                Stretch = SpriteView.StretchMode.Fit
            };
            icon.SetEntity(entity);
            AddChild(icon);
        }
        else if (!string.IsNullOrEmpty(entry.PrototypeId) &&
                 _proto.TryIndex<EntityPrototype>(entry.PrototypeId, out _))
        {
            var icon = new EntityPrototypeView
            {
                SetSize = new System.Numerics.Vector2(24, 24),
                Stretch = SpriteView.StretchMode.Fit
            };
            icon.SetPrototype(entry.PrototypeId);
            AddChild(icon);
        }
    }

    public void UpdateEntry(CFWorkbenchStoredEntry newEntry)
    {
        _entry = newEntry;
        UpdateLabelAndButton();
    }

    private void UpdateLabelAndButton()
    {
        var labelText = _entry.Name;
        if (_entry.StackCount > 0)
        {
            labelText += $" x{_entry.StackCount}";
        }

        if (_isRecipe && !string.IsNullOrEmpty(_entry.BlueprintRecipeId))
        {
            var isInfinite = _entry.BlueprintUsesRemaining < 0 || _entry.BlueprintMaxUses < 0;
            if (!isInfinite)
            {
                labelText += $" ({Loc.GetString("cf-blueprint-uses-compact", ("remaining", _entry.BlueprintUsesRemaining.ToString()), ("max", _entry.BlueprintMaxUses.ToString()))})";

                if (_entry.BlueprintUsesRemaining <= 0)
                    labelText += $" ({Loc.GetString("cf-blueprint-faded-short")})";
            }
        }

        _label.Text = labelText;

        _removeButton.Disabled = !_entry.CanRemove;
        _removeButton.ToolTip = _entry.CanRemove
            ? null
            : Loc.GetString("cf-workbench-cant-remove-builtin");
    }
}
