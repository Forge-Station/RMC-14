using Content.Shared._Forge.Factions;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;

namespace Content.Client._Forge.Special.UI;

/// <summary>
///     A row displaying faction reputation with a progress bar.
///     Format: [Faction Name] [▓▓▓▓░░░░░░] [Level] [Value]
/// </summary>
public sealed class CFSpecialFactionRow : Control
{
    public event Action<CFReputationDisplayData>? OnSelected;

    private readonly CFReputationDisplayData _data;
    private readonly Label _progressLabel;

    // Progress bar characters
    private const char FilledChar = '▓';
    private const char EmptyChar = '░';
    private const int ProgressBarSegments = 11; // Match 11 reputation levels

    public CFSpecialFactionRow(CFReputationDisplayData data)
    {
        _data = data;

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

        // Faction name - expands to fill available space
        var nameLabel = new Label
        {
            Text = data.FactionName,
            HorizontalExpand = true,
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#AAAAAA")
        };

        // Progress bar - right-aligned for consistent positioning
        _progressLabel = new Label
        {
            Text = GetProgressBar(data.ReputationValue),
            MinWidth = 130,
            HorizontalAlignment = HAlignment.Right,
            StyleClasses = { "monospace" },
            Modulate = GetProgressColor(data.ReputationValue),
            Margin = new Thickness(8, 0, 0, 0)
        };

        container.AddChild(prefixLabel);
        container.AddChild(nameLabel);
        container.AddChild(_progressLabel);

        AddChild(container);

        // Enable click handling
        MouseFilter = MouseFilterMode.Pass;
        OnKeyBindDown += HandleKeyBindDown;
    }

    private void HandleKeyBindDown(GUIBoundKeyEventArgs args)
    {
        if (args.Function != EngineKeyFunctions.UIClick)
            return;

        OnSelected?.Invoke(_data);
        args.Handle();
    }

    /// <summary>
    ///     Creates a progress bar string based on reputation value.
    ///     -100 = all empty left, 0 = middle, +100 = all filled right
    /// </summary>
    private static string GetProgressBar(int reputation)
    {
        // Map -100 to +100 onto 0 to 11 segments
        // -100 = 0 filled, 0 = 5.5 filled, +100 = 11 filled
        var normalized = (reputation + 100) / 200f; // 0.0 to 1.0
        var filled = (int)Math.Round(normalized * ProgressBarSegments);
        filled = Math.Clamp(filled, 0, ProgressBarSegments);

        return new string(FilledChar, filled) + new string(EmptyChar, ProgressBarSegments - filled);
    }

    /// <summary>
    ///     Gets progress bar color based on reputation value.
    /// </summary>
    private static Color GetProgressColor(int reputation)
    {
        if (reputation < -40)
            return Color.FromHex("#AA4444"); // Red for very negative
        if (reputation < 0)
            return Color.FromHex("#AA6644"); // Orange-red for negative
        if (reputation == 0)
            return Color.FromHex("#AA8844"); // Amber for neutral
        if (reputation < 40)
            return Color.FromHex("#88AA66"); // Yellow-green for positive
        return Color.FromHex("#66AA66"); // Green for very positive
    }

    /// <summary>
    ///     Updates the row with new reputation data.
    /// </summary>
    public void UpdateData(CFReputationDisplayData data)
    {
        _progressLabel.Text = GetProgressBar(data.ReputationValue);
        _progressLabel.Modulate = GetProgressColor(data.ReputationValue);
    }
}
