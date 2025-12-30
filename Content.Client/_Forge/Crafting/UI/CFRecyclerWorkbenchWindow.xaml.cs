using Content.Shared._Forge.Crafting.UI;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Client.UserInterface.XAML;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.Crafting.UI;

/// <summary>
/// Window for the Recycler Workbench UI.
/// Displays input items, estimated outputs, and output items in a 3-column layout.
/// </summary>
public sealed class CFRecyclerWorkbenchWindow : DefaultWindow
{
    private static readonly Color ActiveColor = Color.LimeGreen;

    [Dependency] private readonly IPrototypeManager _proto = null!;
    [Dependency] private readonly IEntityManager _entManager = null!;

    private readonly SpriteSystem _spriteSystem;

    public event Action? OnInsert;
    public event Action<NetEntity>? OnRemoveInput;
    public event Action? OnExtractAll;
    public event Action? OnDisassemble;

    private readonly Button _insertButton;
    private readonly Button _extractAllButton;
    private readonly Button _disassembleButton;
    private readonly BoxContainer _inputList;
    private readonly BoxContainer _estimatedList;
    private readonly BoxContainer _outputList;

    public CFRecyclerWorkbenchWindow()
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);

        _spriteSystem = _entManager.System<SpriteSystem>();

        _insertButton = FindControl<Button>("InsertButton");
        _extractAllButton = FindControl<Button>("ExtractAllButton");
        _disassembleButton = FindControl<Button>("DisassembleButton");
        _inputList = FindControl<BoxContainer>("InputList");
        _estimatedList = FindControl<BoxContainer>("EstimatedList");
        _outputList = FindControl<BoxContainer>("OutputList");

        _insertButton.OnPressed += _ => OnInsert?.Invoke();
        _extractAllButton.OnPressed += _ => OnExtractAll?.Invoke();
        _disassembleButton.OnPressed += _ => OnDisassemble?.Invoke();
    }

    /// <summary>
    /// Updates the window with new state from the server.
    /// </summary>
    public void UpdateState(CFRecyclerWorkbenchUiState state)
    {
        UpdateInputList(state.InputItems);
        UpdateEstimatedList(state.EstimatedOutputs);
        UpdateOutputList(state.OutputItems);
        UpdateDisassembleButton(state);
    }

    private void UpdateInputList(List<CFRecyclerInputEntry> items)
    {
        _inputList.RemoveAllChildren();

        if (items.Count == 0)
        {
            _inputList.AddChild(new Label
            {
                Text = Loc.GetString("cf-recycler-empty-input"),
                StyleClasses = { "LabelSubText" },
                HorizontalAlignment = HAlignment.Center,
            });
            return;
        }

        foreach (var entry in items)
        {
            _inputList.AddChild(CreateInputRow(entry));
        }
    }

    private void UpdateEstimatedList(List<CFRecyclerEstimatedOutput> estimates)
    {
        _estimatedList.RemoveAllChildren();

        if (estimates.Count == 0)
        {
            _estimatedList.AddChild(new Label
            {
                Text = Loc.GetString("cf-recycler-no-estimates"),
                StyleClasses = { "LabelSubText" },
                HorizontalAlignment = HAlignment.Center
            });
            return;
        }

        foreach (var estimate in estimates)
        {
            _estimatedList.AddChild(CreateEstimatedRow(estimate));
        }
    }

    private void UpdateOutputList(List<CFRecyclerOutputEntry> items)
    {
        _outputList.RemoveAllChildren();

        if (items.Count == 0)
        {
            _outputList.AddChild(new Label
            {
                Text = Loc.GetString("cf-recycler-empty-output"),
                StyleClasses = { "LabelSubText" },
                HorizontalAlignment = HAlignment.Center,
            });
            return;
        }

        foreach (var entry in items)
        {
            _outputList.AddChild(CreateOutputRow(entry));
        }
    }

    private void UpdateDisassembleButton(CFRecyclerWorkbenchUiState state)
    {
        _disassembleButton.Disabled = !state.CanRecycle || state.IsRecycling;
        _disassembleButton.Modulate = state.IsRecycling ? ActiveColor : Color.White;
    }

    private BoxContainer CreateInputRow(CFRecyclerInputEntry entry)
    {
        var row = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            Margin = new Thickness(0, 2, 0, 2),
            HorizontalExpand = true
        };

        if (!string.IsNullOrEmpty(entry.PrototypeId) &&
            _proto.TryIndex<EntityPrototype>(entry.PrototypeId, out var proto))
        {
            var icon = new TextureRect
            {
                MinSize = new System.Numerics.Vector2(24, 24),
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                Texture = _spriteSystem.GetPrototypeIcon(proto).Default
            };
            row.AddChild(icon);
        }

        var labelText = entry.Name;
        if (entry.StackCount > 0)
            labelText += $" x{entry.StackCount}";

        row.AddChild(new Label
        {
            Text = labelText,
            VerticalAlignment = VAlignment.Center,
            HorizontalExpand = true,
            Margin = new Thickness(4, 0, 4, 0)
        });

        var removeButton = new Button
        {
            Text = "X",
            MinWidth = 28,
            MinHeight = 24,
        };
        var inputEntity = entry.Entity;
        removeButton.OnPressed += _ => OnRemoveInput?.Invoke(inputEntity);
        row.AddChild(removeButton);

        return row;
    }

    private BoxContainer CreateEstimatedRow(CFRecyclerEstimatedOutput estimate)
    {
        var row = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            Margin = new Thickness(0, 2, 0, 2),
            HorizontalExpand = true,
        };

        if (!string.IsNullOrEmpty(estimate.PrototypeId) &&
            _proto.TryIndex<EntityPrototype>(estimate.PrototypeId, out var proto))
        {
            var icon = new TextureRect
            {
                MinSize = new System.Numerics.Vector2(24, 24),
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                Texture = _spriteSystem.GetPrototypeIcon(proto).Default
            };
            row.AddChild(icon);
        }

        var countText = estimate.GuaranteedCount == estimate.MaxCount
            ? estimate.MaxCount.ToString()
            : $"{estimate.GuaranteedCount}-{estimate.MaxCount} (~{estimate.ExpectedCount:F0})";

        row.AddChild(new Label
        {
            Text = $"{estimate.Name}: {countText}",
            VerticalAlignment = VAlignment.Center,
            HorizontalExpand = true,
            Margin = new Thickness(4, 0, 0, 0)
        });

        return row;
    }

    private BoxContainer CreateOutputRow(CFRecyclerOutputEntry entry)
    {
        var row = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            Margin = new Thickness(0, 2, 0, 2),
            HorizontalExpand = true
        };

        if (!string.IsNullOrEmpty(entry.PrototypeId) &&
            _proto.TryIndex<EntityPrototype>(entry.PrototypeId, out var proto))
        {
            var icon = new TextureRect
            {
                MinSize = new System.Numerics.Vector2(24, 24),
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                Texture = _spriteSystem.GetPrototypeIcon(proto).Default
            };
            row.AddChild(icon);
        }

        var labelText = entry.Name;
        if (entry.StackCount > 0)
            labelText += $" x{entry.StackCount}";

        row.AddChild(new Label
        {
            Text = labelText,
            VerticalAlignment = VAlignment.Center,
            HorizontalExpand = true,
            Margin = new Thickness(4, 0, 0, 0),
        });

        return row;
    }
}
