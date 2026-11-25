using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;

namespace Content.Client._Forge.Special.UI;

/// <summary>
///     A row displaying a skill value.
///     Format: [Skill Name]    [Value%]
/// </summary>
public sealed class CFSpecialSkillRow : Control
{
    public event Action<string>? OnSelected;

    private readonly string _nameLocKey;
    private readonly Label _valueLabel;

    public CFSpecialSkillRow(string nameLocKey, string value)
    {
        _nameLocKey = nameLocKey;

        var container = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            HorizontalExpand = true
        };

        // Terminal bullet prefix *
        var prefixLabel = new Label
        {
            Text = "* ",
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#4A7A4A")
        };

        var nameLabel = new Label
        {
            Text = Loc.GetString(nameLocKey),
            HorizontalExpand = true,
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#AAAAAA")  // Dim for secondary info
        };

        _valueLabel = new Label
        {
            Text = value,
            MinWidth = 45,
            HorizontalAlignment = HAlignment.Right,
            StyleClasses = { "monospace" },
            Modulate = GetSkillColor(value)
        };

        container.AddChild(prefixLabel);
        container.AddChild(nameLabel);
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
        _valueLabel.Modulate = GetSkillColor(value);
    }

    // Terminal-appropriate skill colors
    private static Color GetSkillColor(string value)
    {
        // Parse percentage value
        if (int.TryParse(value.TrimEnd('%'), out var percent))
        {
            return percent switch
            {
                >= 80 => Color.FromHex("#88CC88"),  // Bright terminal green
                >= 60 => Color.FromHex("#66AA66"),  // Good terminal green
                >= 40 => Color.FromHex("#888888"),  // Gray
                >= 20 => Color.FromHex("#AA8844"),  // Amber warning
                _ => Color.FromHex("#AA6644")       // Dim orange-red
            };
        }
        return Color.White;
    }
}
