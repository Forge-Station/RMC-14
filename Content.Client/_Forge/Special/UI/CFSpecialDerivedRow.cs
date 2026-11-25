using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;

namespace Content.Client._Forge.Special.UI;

/// <summary>
///     A row displaying a derived stat (calculated from SPECIAL).
///     Format: [Stat Name]: [Value]
/// </summary>
public sealed class CFSpecialDerivedRow : Control
{
    public event Action<string>? OnSelected;

    private readonly string _nameLocKey;
    private readonly Label _valueLabel;

    public CFSpecialDerivedRow(string nameLocKey, string value)
    {
        _nameLocKey = nameLocKey;

        var container = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            HorizontalExpand = true
        };

        // Terminal prefix >
        var prefixLabel = new Label
        {
            Text = "> ",
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#3A5A3A")
        };

        var nameLabel = new Label
        {
            Text = Loc.GetString(nameLocKey),
            HorizontalExpand = true,
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#AAAAAA")  // Dim for secondary info
        };

        // Dots connector for terminal look
        var dotsLabel = new Label
        {
            Text = "...",
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#3A5A3A"),
            Margin = new Thickness(4, 0, 4, 0)
        };

        _valueLabel = new Label
        {
            Text = value,
            MinWidth = 50,
            HorizontalAlignment = HAlignment.Right,
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#66AA66")  // Terminal green
        };

        container.AddChild(prefixLabel);
        container.AddChild(nameLabel);
        container.AddChild(dotsLabel);
        container.AddChild(_valueLabel);

        AddChild(container);

        // Enable click handling using standard RMC pattern
        MouseFilter = MouseFilterMode.Pass;
        OnKeyBindDown += HandleKeyBindDown;
    }

    private void HandleKeyBindDown(GUIBoundKeyEventArgs args)
    {
        if (args.Function != EngineKeyFunctions.UIClick)
            return;

        OnSelected?.Invoke(_nameLocKey);
        args.Handle();
    }

    public void SetValue(string value)
    {
        _valueLabel.Text = value;
    }
}
