using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;

namespace Content.Client._Forge.Special.UI;

/// <summary>
///     Terminal-styled dialog for renaming a squad.
/// </summary>
public sealed class CFSquadRenameDialog : DefaultWindow
{
    public event Action<string>? OnConfirmed;

    private readonly LineEdit _nameInput;

    public CFSquadRenameDialog(string currentName)
    {
        Title = Loc.GetString("cf-squad-rename-dialog-title");
        SetSize = new Vector2i(400, 140);
        Resizable = false;

        // Terminal-style outer panel
        var outerPanel = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BorderColor = Color.FromHex("#4A7A4A"),
                BorderThickness = new Thickness(2),
                BackgroundColor = Color.FromHex("#1A1A1A")
            }
        };

        var container = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            Margin = new Thickness(16),
            HorizontalAlignment = HAlignment.Center
        };

        // Label
        var label = new Label
        {
            Text = Loc.GetString("cf-squad-rename-label"),
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#66AA66"),
            HorizontalAlignment = HAlignment.Center,
            Margin = new Thickness(0, 0, 0, 8)
        };
        container.AddChild(label);

        // Name input
        _nameInput = new LineEdit
        {
            Text = currentName,
            PlaceHolder = Loc.GetString("cf-squad-rename-placeholder"),
            HorizontalExpand = true,
            Margin = new Thickness(0, 0, 0, 16)
        };
        container.AddChild(_nameInput);

        // Terminal-style buttons
        var buttonContainer = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            HorizontalAlignment = HAlignment.Center
        };

        // Cancel button with terminal brackets
        var cancelBracketLeft = new Label
        {
            Text = "[ ",
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#3A5A3A"),
            VerticalAlignment = VAlignment.Center
        };
        buttonContainer.AddChild(cancelBracketLeft);

        var cancelButton = new Button
        {
            Text = Loc.GetString("cf-squad-cancel-button"),
            StyleClasses = { "OpenBoth" },
            MinWidth = 80
        };
        cancelButton.OnPressed += _ => Close();
        buttonContainer.AddChild(cancelButton);

        var cancelBracketRight = new Label
        {
            Text = " ]",
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#3A5A3A"),
            VerticalAlignment = VAlignment.Center
        };
        buttonContainer.AddChild(cancelBracketRight);

        // Spacer
        var spacer = new Control { MinWidth = 16 };
        buttonContainer.AddChild(spacer);

        // Confirm button with terminal brackets
        var confirmBracketLeft = new Label
        {
            Text = "[ ",
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#3A5A3A"),
            VerticalAlignment = VAlignment.Center
        };
        buttonContainer.AddChild(confirmBracketLeft);

        var confirmButton = new Button
        {
            Text = Loc.GetString("cf-squad-confirm-button"),
            StyleClasses = { "OpenBoth" },
            MinWidth = 80
        };
        confirmButton.OnPressed += _ =>
        {
            var newName = _nameInput.Text?.Trim();
            if (!string.IsNullOrEmpty(newName))
            {
                OnConfirmed?.Invoke(newName);
            }
            Close();
        };
        buttonContainer.AddChild(confirmButton);

        var confirmBracketRight = new Label
        {
            Text = " ]",
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#3A5A3A"),
            VerticalAlignment = VAlignment.Center
        };
        buttonContainer.AddChild(confirmBracketRight);

        container.AddChild(buttonContainer);
        outerPanel.AddChild(container);
        AddChild(outerPanel);
    }
}
