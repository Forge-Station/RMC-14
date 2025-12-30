using Content.Shared._Forge.Crafting.UI;
using Content.Shared.FixedPoint;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Client.UserInterface.XAML;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Client._Forge.Crafting.UI;

/// <summary>
/// Window for the Smelting Furnace UI.
/// Displays input items, temperature/fuel status, crucible contents, and available recipes.
/// </summary>
public sealed class CFSmeltingFurnaceWindow : DefaultWindow
{
    private static readonly Color MoltenColor = Color.FromHex("#FF6600");
    private static readonly Color SolidColor = Color.Gray;
    private static readonly Color ColdColor = Color.FromHex("#4488FF");
    private static readonly Color HotColor = Color.FromHex("#FF4400");
    private static readonly Color ActiveColor = Color.LimeGreen;

    [Dependency] private readonly IPrototypeManager _proto = null!;
    [Dependency] private readonly IEntityManager _entManager = null!;
    [Dependency] private readonly IGameTiming _timing = null!;

    private readonly SpriteSystem _spriteSystem;

    public event Action? OnToggle;
    public event Action? OnInsertInput;
    public event Action? OnInsertFuel;
    public event Action<NetEntity>? OnRemoveFuel;
    public event Action<string>? OnCast;

    private readonly Button _insertInputButton;
    private readonly Button _insertFuelButton;
    private readonly Button _toggleButton;
    private readonly Label _temperatureLabel;
    private readonly ProgressBar _temperatureBar;
    private readonly Label _fuelStatusLabel;
    private readonly Label _crucibleCapacityLabel;
    private readonly BoxContainer _inputList;
    private readonly BoxContainer _fuelList;
    private readonly BoxContainer _crucibleList;
    private readonly BoxContainer _recipeList;

    private List<CFSmeltingInputEntry>? _cachedInputItems;
    private List<CFSmeltingFuelEntry>? _cachedFuelItems;
    private List<CFSmeltingCrucibleEntry>? _cachedCrucibleContents;
    private List<CFSmeltingRecipeEntry>? _cachedRecipes;
    private bool _cachedIsCasting;
    private float _cachedCrucibleTemperature;
    private float _cachedSolidFuelTime;
    private FixedPoint2 _cachedLiquidFuelAmount;
    private TimeSpan _lastTemperatureUpdate;

    private bool _cachedIsLit;
    private bool _cachedIsActivelySmelting;

    private readonly List<(Button Button, Action<BaseButton.ButtonEventArgs> Handler)> _inputButtonHandlers = new();
    private readonly List<(Button Button, Action<BaseButton.ButtonEventArgs> Handler)> _fuelButtonHandlers = new();
    private readonly List<(Button Button, Action<BaseButton.ButtonEventArgs> Handler)> _recipeButtonHandlers = new();

    private Action<BaseButton.ButtonEventArgs>? _insertInputHandler;
    private Action<BaseButton.ButtonEventArgs>? _insertFuelHandler;
    private Action<BaseButton.ButtonEventArgs>? _toggleHandler;

    public CFSmeltingFurnaceWindow()
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);

        _spriteSystem = _entManager.System<SpriteSystem>();

        _insertInputButton = FindControl<Button>("InsertInputButton");
        _insertFuelButton = FindControl<Button>("InsertFuelButton");
        _toggleButton = FindControl<Button>("ToggleButton");
        _temperatureLabel = FindControl<Label>("TemperatureLabel");
        _temperatureBar = FindControl<ProgressBar>("TemperatureBar");
        _fuelStatusLabel = FindControl<Label>("FuelStatusLabel");
        _crucibleCapacityLabel = FindControl<Label>("CrucibleCapacityLabel");
        _inputList = FindControl<BoxContainer>("InputList");
        _fuelList = FindControl<BoxContainer>("FuelList");
        _crucibleList = FindControl<BoxContainer>("CrucibleList");
        _recipeList = FindControl<BoxContainer>("RecipeList");

        _insertInputHandler = _ => OnInsertInput?.Invoke();
        _insertFuelHandler = _ => OnInsertFuel?.Invoke();
        _toggleHandler = _ => OnToggle?.Invoke();

        _insertInputButton.OnPressed += _insertInputHandler;
        _insertFuelButton.OnPressed += _insertFuelHandler;
        _toggleButton.OnPressed += _toggleHandler;
    }

    /// <summary>
    /// Clears button handlers for a specific list.
    /// </summary>
    private void ClearButtonHandlers(List<(Button Button, Action<BaseButton.ButtonEventArgs> Handler)> handlers)
    {
        foreach (var (button, handler) in handlers)
        {
            button.OnPressed -= handler;
        }
        handlers.Clear();
    }

    /// <summary>
    /// Registers a dynamic button's event handler for later cleanup.
    /// </summary>
    private void RegisterButtonHandler(
        List<(Button Button, Action<BaseButton.ButtonEventArgs> Handler)> handlers,
        Button button,
        Action<BaseButton.ButtonEventArgs> handler)
    {
        button.OnPressed += handler;
        handlers.Add((button, handler));
    }

    /// <summary>
    /// Cleans up all event subscriptions. Call this before closing the window.
    /// </summary>
    public void Cleanup()
    {
        if (_insertInputHandler != null)
            _insertInputButton.OnPressed -= _insertInputHandler;
        if (_insertFuelHandler != null)
            _insertFuelButton.OnPressed -= _insertFuelHandler;
        if (_toggleHandler != null)
            _toggleButton.OnPressed -= _toggleHandler;

        ClearButtonHandlers(_inputButtonHandlers);
        ClearButtonHandlers(_fuelButtonHandlers);
        ClearButtonHandlers(_recipeButtonHandlers);

        _insertInputHandler = null;
        _insertFuelHandler = null;
        _toggleHandler = null;
    }

    /// <summary>
    /// Updates the window with new state from the server.
    /// Only rebuilds lists when they actually change.
    /// </summary>
    public void UpdateState(CFSmeltingFurnaceUiState state)
    {
        var now = _timing.CurTime;
        if (now - _lastTemperatureUpdate >= TimeSpan.FromSeconds(1))
        {
            UpdateTemperatureDisplay(state);
            UpdateCrucibleCapacity(state);
            _lastTemperatureUpdate = now;
        }

        UpdateToggleButton(state);

        const float ambientTemp = 293.15f;
        var isActivelySmelting = state.CurrentTemperature > ambientTemp + 10f;

        var smeltingStateChanged = _cachedIsLit != state.IsLit || _cachedIsActivelySmelting != isActivelySmelting;
        if (!InputListEquals(state.InputItems) || smeltingStateChanged)
        {
            UpdateInputList(state.InputItems, isActivelySmelting);
            _cachedInputItems = new List<CFSmeltingInputEntry>(state.InputItems);
            _cachedIsLit = state.IsLit;
            _cachedIsActivelySmelting = isActivelySmelting;
        }

        if (!FuelListEquals(state.FuelItems, state.SolidFuelTimeRemaining, state.LiquidFuelAmount))
        {
            UpdateFuelDisplay(state);
            _cachedFuelItems = new List<CFSmeltingFuelEntry>(state.FuelItems);
            _cachedSolidFuelTime = state.SolidFuelTimeRemaining;
            _cachedLiquidFuelAmount = state.LiquidFuelAmount;
        }

        var tempChanged = Math.Abs(_cachedCrucibleTemperature - state.CurrentTemperature) > 1f;
        if (!CrucibleListEquals(state.CrucibleContents) || tempChanged)
        {
            UpdateCrucibleList(state.CrucibleContents, state.CurrentTemperature);
            _cachedCrucibleContents = new List<CFSmeltingCrucibleEntry>(state.CrucibleContents);
            _cachedCrucibleTemperature = state.CurrentTemperature;
        }

        if (!RecipeListEquals(state.AvailableRecipes) || _cachedIsCasting != state.IsCasting)
        {
            UpdateRecipeList(state.AvailableRecipes, state.IsCasting);
            _cachedRecipes = new List<CFSmeltingRecipeEntry>(state.AvailableRecipes);
            _cachedIsCasting = state.IsCasting;
        }
    }

    private void UpdateTemperatureDisplay(CFSmeltingFurnaceUiState state)
    {
        _temperatureLabel.Text = $"{state.CurrentTemperature:F0} K";

        var progress = state.MaxTemperature > 0
            ? state.CurrentTemperature / state.MaxTemperature
            : 0f;

        _temperatureBar.Value = progress;

        var tempColor = Color.InterpolateBetween(ColdColor, HotColor, progress);
        _temperatureBar.Modulate = tempColor;
    }

    private void UpdateToggleButton(CFSmeltingFurnaceUiState state)
    {
        if (state.IsLit)
        {
            _toggleButton.Text = Loc.GetString("cf-furnace-extinguish");
            _toggleButton.Modulate = HotColor;
            _toggleButton.Disabled = false;
        }
        else
        {
            _toggleButton.Text = Loc.GetString("cf-furnace-ignite");
            _toggleButton.Modulate = Color.White;

            var hasFuel = state.SolidFuelTimeRemaining > 0 ||
                          state.LiquidFuelAmount > 0 ||
                          state.FuelItems.Count > 0;
            _toggleButton.Disabled = !hasFuel;
        }
    }

    private void UpdateFuelDisplay(CFSmeltingFurnaceUiState state)
    {
        ClearButtonHandlers(_fuelButtonHandlers);
        _fuelList.RemoveAllChildren();

        if (state.SolidFuelTimeRemaining > 0 || state.LiquidFuelAmount > 0)
        {
            var statusParts = new List<string>();

            if (state.SolidFuelTimeRemaining > 0)
                statusParts.Add($"{state.SolidFuelTimeRemaining:F0}s");

            if (state.LiquidFuelAmount > 0)
                statusParts.Add($"{state.LiquidFuelAmount}u");

            _fuelStatusLabel.Text = string.Join(" + ", statusParts);
        }
        else
        {
            _fuelStatusLabel.Text = Loc.GetString("cf-furnace-fuel-empty");
        }

        foreach (var fuel in state.FuelItems)
        {
            _fuelList.AddChild(CreateFuelRow(fuel));
        }

        if (state.FuelItems.Count == 0)
        {
            _fuelList.AddChild(new Label
            {
                Text = Loc.GetString("cf-furnace-no-fuel-items"),
                StyleClasses = { "LabelSubText" },
                Modulate = Color.Gray
            });
        }
    }

    private void UpdateInputList(List<CFSmeltingInputEntry> items, bool isActivelySmelting)
    {
        ClearButtonHandlers(_inputButtonHandlers);
        _inputList.RemoveAllChildren();

        for (var i = 0; i < items.Count; i++)
        {
            var isFirst = i == 0;
            _inputList.AddChild(CreateInputRow(items[i], isFirst, isActivelySmelting));
        }

        if (items.Count == 0)
        {
            _inputList.AddChild(new Label
            {
                Text = Loc.GetString("cf-furnace-empty-input"),
                StyleClasses = { "LabelSubText" },
                HorizontalAlignment = HAlignment.Center,
                Modulate = Color.Gray
            });
        }
    }

    private void UpdateCrucibleList(List<CFSmeltingCrucibleEntry> contents, float currentTemp)
    {
        _crucibleList.RemoveAllChildren();

        foreach (var entry in contents)
        {
            _crucibleList.AddChild(CreateCrucibleRow(entry, currentTemp));
        }

        if (contents.Count == 0)
        {
            _crucibleList.AddChild(new Label
            {
                Text = Loc.GetString("cf-furnace-empty-crucible"),
                StyleClasses = { "LabelSubText" },
                HorizontalAlignment = HAlignment.Center,
                Modulate = Color.Gray,
            });
        }
    }

    private void UpdateCrucibleCapacity(CFSmeltingFurnaceUiState state)
    {
        _crucibleCapacityLabel.Text = $"{state.CrucibleVolume}/{state.CrucibleMaxVolume}";

        var ratio = state.CrucibleMaxVolume > 0
            ? (float)state.CrucibleVolume / (float)state.CrucibleMaxVolume
            : 0f;

        if (ratio >= 1f)
            _crucibleCapacityLabel.FontColorOverride = Color.Red;
        else if (ratio >= 0.8f)
            _crucibleCapacityLabel.FontColorOverride = Color.Orange;
        else
            _crucibleCapacityLabel.FontColorOverride = Color.White;
    }

    private void UpdateRecipeList(List<CFSmeltingRecipeEntry> recipes, bool isCasting)
    {
        ClearButtonHandlers(_recipeButtonHandlers);
        _recipeList.RemoveAllChildren();

        foreach (var recipe in recipes)
        {
            _recipeList.AddChild(CreateRecipeRow(recipe, isCasting));
        }

        if (recipes.Count == 0)
        {
            _recipeList.AddChild(new Label
            {
                Text = Loc.GetString("cf-furnace-no-recipes"),
                StyleClasses = { "LabelSubText" },
                HorizontalAlignment = HAlignment.Center,
                Modulate = Color.Gray,
            });
        }
    }

    private BoxContainer CreateInputRow(CFSmeltingInputEntry entry, bool isFirstItem, bool isActivelySmelting)
    {
        var row = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            Margin = new Thickness(0, 2, 0, 2),
            HorizontalExpand = true,
        };

        if (isFirstItem && isActivelySmelting)
        {
            var panel = new PanelContainer
            {
                HorizontalExpand = true
            };
            panel.PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#FF8800").WithAlpha(0.3f) // Orange highlight
            };
            panel.AddChild(row);

            var wrapper = new BoxContainer
            {
                Orientation = BoxContainer.LayoutOrientation.Vertical,
                HorizontalExpand = true,
            };
            wrapper.AddChild(panel);

            AddInputRowContents(row, entry);

            return wrapper;
        }

        AddInputRowContents(row, entry);
        return row;
    }

    private void AddInputRowContents(BoxContainer row, CFSmeltingInputEntry entry)
    {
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
        if (entry.StackCount > 1)
            labelText += $" x{entry.StackCount}";

        row.AddChild(new Label
        {
            Text = labelText,
            VerticalAlignment = VAlignment.Center,
            HorizontalExpand = true,
            Margin = new Thickness(4, 0, 4, 0)
        });
    }

    private BoxContainer CreateFuelRow(CFSmeltingFuelEntry entry)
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
                MinSize = new System.Numerics.Vector2(20, 20),
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                Texture = _spriteSystem.GetPrototypeIcon(proto).Default
            };
            row.AddChild(icon);
        }

        var labelText = entry.Name;
        if (entry.StackCount > 1)
            labelText += $" x{entry.StackCount}";

        labelText += $" ({entry.BurnTime:F0}s)";

        row.AddChild(new Label
        {
            Text = labelText,
            VerticalAlignment = VAlignment.Center,
            HorizontalExpand = true,
            Margin = new Thickness(4, 0, 4, 0),
            FontColorOverride = Color.FromHex("#FFAA44")
        });

        var removeButton = new Button
        {
            Text = "X",
            MinWidth = 24,
            MinHeight = 20
        };
        var fuelEntity = entry.Entity; // Capture for lambda
        RegisterButtonHandler(_fuelButtonHandlers, removeButton, _ => OnRemoveFuel?.Invoke(fuelEntity));
        row.AddChild(removeButton);

        return row;
    }

    private BoxContainer CreateCrucibleRow(CFSmeltingCrucibleEntry entry, float currentTemp)
    {
        var row = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            Margin = new Thickness(0, 2, 0, 2),
            HorizontalExpand = true
        };

        var statusIndicator = new PanelContainer
        {
            MinSize = new System.Numerics.Vector2(8, 8),
            MaxSize = new System.Numerics.Vector2(8, 8),
            Modulate = entry.IsMolten ? MoltenColor : SolidColor,
            Margin = new Thickness(0, 0, 6, 0)
        };
        row.AddChild(statusIndicator);

        var labelText = entry.Name + ": " + entry.Amount + "u";

        var label = new Label
        {
            Text = labelText,
            VerticalAlignment = VAlignment.Center,
            HorizontalExpand = true
        };

        if (entry.IsMolten)
        {
            label.FontColorOverride = MoltenColor;
        }
        else
        {
            label.FontColorOverride = SolidColor;
            if (entry.MeltingPoint.HasValue)
            {
                var tempNeeded = entry.MeltingPoint.Value - currentTemp;
                if (tempNeeded > 0)
                    label.Text += " " + Loc.GetString("cf-furnace-needs-heat", ("temp", (int)tempNeeded));
                else
                    label.Text += " " + Loc.GetString("cf-furnace-solid-suffix");
            }
            else
            {
                label.Text += " " + Loc.GetString("cf-furnace-solid-suffix");
            }
        }

        row.AddChild(label);

        return row;
    }

    private BoxContainer CreateRecipeRow(CFSmeltingRecipeEntry recipe, bool isCasting)
    {
        var row = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            Margin = new Thickness(0, 2, 0, 2),
            HorizontalExpand = true
        };

        if (!string.IsNullOrEmpty(recipe.ResultPrototypeId) &&
            _proto.TryIndex<EntityPrototype>(recipe.ResultPrototypeId, out var proto))
        {
            var icon = new TextureRect
            {
                MinSize = new System.Numerics.Vector2(24, 24),
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                Texture = _spriteSystem.GetPrototypeIcon(proto).Default
            };
            row.AddChild(icon);
        }

        var nameText = recipe.Name;
        if (recipe.ResultCount > 1)
            nameText += $" x{recipe.ResultCount}";

        var castButton = new Button
        {
            Text = nameText,
            HorizontalExpand = true,
            HorizontalAlignment = HAlignment.Left,
            Disabled = !recipe.CanCast || isCasting,
            Margin = new Thickness(4, 0, 4, 0)
        };

        if (!recipe.CanCast)
            castButton.Modulate = Color.Gray;
        else if (isCasting)
            castButton.Modulate = ActiveColor;

        var msg = new FormattedMessage();
        msg.AddText(recipe.Name);
        msg.PushNewline();

        if (!string.IsNullOrWhiteSpace(recipe.Description))
        {
            msg.AddText(recipe.Description);
            msg.PushNewline();
        }

        // Display required materials
        if (recipe.RequiredReagents.Count > 0)
        {
            msg.AddText(Loc.GetString("cf-requirements-header"));
            msg.PushNewline();
            foreach (var reagent in recipe.RequiredReagents)
            {
                msg.AddText($"• {reagent.Name}: {reagent.RequiredAmount}u");
                msg.PushNewline();
            }
        }

        if (recipe.CanCast)
        {
            msg.PushColor(Color.LimeGreen);
            msg.AddText(Loc.GetString("cf-furnace-ready-to-cast"));
            msg.Pop();
        }
        else if (!string.IsNullOrWhiteSpace(recipe.UnavailableReason))
        {
            msg.PushColor(Color.Orange);
            msg.AddText(recipe.UnavailableReason);
            msg.Pop();
        }

        var tooltip = new Tooltip();
        tooltip.SetMessage(msg);

        castButton.TooltipDelay = 0;
        castButton.TooltipSupplier = _ => tooltip;

        var recipeId = recipe.RecipeId;
        RegisterButtonHandler(_recipeButtonHandlers, castButton, _ => OnCast?.Invoke(recipeId));
        row.AddChild(castButton);

        return row;
    }

    #region List Comparison Helpers

    private bool InputListEquals(List<CFSmeltingInputEntry> items)
    {
        if (_cachedInputItems == null)
            return false;
        if (_cachedInputItems.Count != items.Count)
            return false;

        for (var i = 0; i < items.Count; i++)
        {
            var cached = _cachedInputItems[i];
            var current = items[i];
            if (cached.Entity != current.Entity ||
                cached.StackCount != current.StackCount)
                return false;
        }
        return true;
    }

    private bool FuelListEquals(List<CFSmeltingFuelEntry> items, float solidTime, FixedPoint2 liquidAmount)
    {
        if (_cachedFuelItems == null)
            return false;
        if (_cachedFuelItems.Count != items.Count)
            return false;

        if (Math.Abs(_cachedSolidFuelTime - solidTime) > 0.5f)
            return false;
        if (_cachedLiquidFuelAmount != liquidAmount)
            return false;

        for (var i = 0; i < items.Count; i++)
        {
            var cached = _cachedFuelItems[i];
            var current = items[i];
            if (cached.Entity != current.Entity ||
                cached.StackCount != current.StackCount)
                return false;
        }
        return true;
    }

    private bool CrucibleListEquals(List<CFSmeltingCrucibleEntry> contents)
    {
        if (_cachedCrucibleContents == null)
            return false;
        if (_cachedCrucibleContents.Count != contents.Count)
            return false;

        for (var i = 0; i < contents.Count; i++)
        {
            var cached = _cachedCrucibleContents[i];
            var current = contents[i];
            if (cached.ReagentId != current.ReagentId ||
                cached.Amount != current.Amount ||
                cached.IsMolten != current.IsMolten)
                return false;
        }
        return true;
    }

    private bool RecipeListEquals(List<CFSmeltingRecipeEntry> recipes)
    {
        if (_cachedRecipes == null)
            return false;
        if (_cachedRecipes.Count != recipes.Count)
            return false;

        for (var i = 0; i < recipes.Count; i++)
        {
            var cached = _cachedRecipes[i];
            var current = recipes[i];
            if (cached.RecipeId != current.RecipeId ||
                cached.CanCast != current.CanCast)
                return false;
        }
        return true;
    }

    #endregion
}
