using Content.Shared._Forge.Special;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;

namespace Content.Client._Forge.Special.UI;

/// <summary>
///     A row control displaying a single SPECIAL stat with +/- buttons.
///     Format: [ST] [5] [Average] [-] [+]
/// </summary>
public sealed class CFSpecialStatRow : Control
{
    public event Action? OnIncrement;
    public event Action? OnDecrement;
    public event Action? OnSelected;

    private readonly CFSpecialStatType _stat;
    private readonly Label _shortNameLabel;
    private readonly Label _valueLabel;
    private readonly Label _descriptorLabel;
    private readonly Button _decrementButton;
    private readonly Button _incrementButton;
    private int _currentValue = 5;

    public CFSpecialStatRow(CFSpecialStatType stat)
    {
        _stat = stat;

        var container = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            HorizontalExpand = true
        };

        // Terminal bracket prefix [
        var prefixLabel = new Label
        {
            Text = "[",
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#3A5A3A")
        };

        // Short name (ST, PE, etc.) - fixed width, monospace for terminal look
        _shortNameLabel = new Label
        {
            Text = stat.GetShortName(),
            MinWidth = 24,
            MaxWidth = 24,
            HorizontalAlignment = HAlignment.Center,
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#66AA66")  // Unified terminal green
        };

        // Terminal bracket suffix ]
        var suffixLabel = new Label
        {
            Text = "]",
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#3A5A3A")
        };

        // Value display with terminal styling
        var valuePanel = new PanelContainer
        {
            MinWidth = 36,
            HorizontalAlignment = HAlignment.Center,
            Margin = new Thickness(4, 0, 0, 0)
        };
        valuePanel.PanelOverride = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#1A1A1A"),
            BorderColor = Color.FromHex("#3A5A3A"),
            BorderThickness = new Thickness(1),
            ContentMarginLeftOverride = 6,
            ContentMarginRightOverride = 6
        };
        _valueLabel = new Label
        {
            Text = "5",
            HorizontalAlignment = HAlignment.Center,
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#66AA66")
        };
        valuePanel.AddChild(_valueLabel);

        // Descriptor (Very Bad, Bad, Average, Good, Very Good) - monospace
        _descriptorLabel = new Label
        {
            MinWidth = 65,
            HorizontalExpand = true,
            Margin = new Thickness(8, 0, 0, 0),
            StyleClasses = { "monospace" }
        };

        // Decrement button - terminal style <
        _decrementButton = new Button
        {
            Text = "<",
            MinWidth = 26,
            MaxWidth = 26,
            StyleClasses = { "OpenBoth" },
            Margin = new Thickness(4, 0, 0, 0)
        };
        _decrementButton.OnPressed += _ => OnDecrement?.Invoke();

        // Increment button - terminal style >
        _incrementButton = new Button
        {
            Text = ">",
            MinWidth = 26,
            MaxWidth = 26,
            StyleClasses = { "OpenBoth" },
            Margin = new Thickness(2, 0, 0, 0)
        };
        _incrementButton.OnPressed += _ => OnIncrement?.Invoke();

        container.AddChild(prefixLabel);
        container.AddChild(_shortNameLabel);
        container.AddChild(suffixLabel);
        container.AddChild(valuePanel);
        container.AddChild(_descriptorLabel);
        container.AddChild(_decrementButton);
        container.AddChild(_incrementButton);

        AddChild(container);

        // Enable click handling using standard RMC pattern
        MouseFilter = MouseFilterMode.Pass;
        OnKeyBindDown += HandleKeyBindDown;

        UpdateDisplay();
    }

    private void HandleKeyBindDown(GUIBoundKeyEventArgs args)
    {
        if (args.Function != EngineKeyFunctions.UIClick)
            return;

        OnSelected?.Invoke();
        args.Handle();
    }

    public void SetValue(int value, bool canIncrease, bool canDecrease)
    {
        _currentValue = value;
        _incrementButton.Disabled = !canIncrease;
        _decrementButton.Disabled = !canDecrease;
        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        _valueLabel.Text = _currentValue.ToString();
        _descriptorLabel.Text = Loc.GetString(_stat.GetValueDescriptor(_currentValue));
        _descriptorLabel.Modulate = GetValueColor(_currentValue);
    }

    // Unified terminal green for all stats - maintains consistency
    private static Color GetStatColor(CFSpecialStatType stat)
    {
        return Color.FromHex("#66AA66");  // Terminal green for all stats
    }

    // Terminal-appropriate value colors - keeps the green theme
    private static Color GetValueColor(int value)
    {
        return value switch
        {
            <= 2 => Color.FromHex("#AA4444"),  // Muted red for terminal
            <= 4 => Color.FromHex("#AA6644"),  // Muted orange
            5 => Color.FromHex("#888888"),     // Gray for average
            <= 7 => Color.FromHex("#66AA66"),  // Terminal green
            _ => Color.FromHex("#88CC88")      // Bright terminal green
        };
    }
}
