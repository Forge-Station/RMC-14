using Content.Shared._Forge.Factions;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._Forge.Factions.UI;

/// <summary>
///     A row displaying global faction-to-faction reputation.
///     Format: [> Faction Name    ▓▓▓▓▓▓░░░░░  [+250]]
/// </summary>
public sealed class CFFactionRelationRow : Control
{
    // Progress bar characters
    private const char FilledChar = '▓';
    private const char EmptyChar = '░';
    private const int ProgressBarSegments = 11;

    // Global reputation range is -1000 to +1000
    private const int MinGlobalRep = -1000;
    private const int MaxGlobalRep = 1000;

    public CFFactionRelationRow(CFFactionRelationData data)
    {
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

        // Faction name
        var nameLabel = new Label
        {
            Text = data.FactionName,
            HorizontalExpand = true,
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#AAAAAA")
        };

        // Progress bar
        var progressLabel = new Label
        {
            Text = GetProgressBar(data.Reputation),
            MinWidth = 90,
            HorizontalAlignment = HAlignment.Right,
            StyleClasses = { "monospace" },
            Modulate = GetProgressColor(data.Reputation),
            Margin = new Thickness(8, 0, 0, 0)
        };

        // Numeric value
        var valueLabel = new Label
        {
            Text = $"[{(data.Reputation >= 0 ? "+" : "")}{data.Reputation}]",
            MinWidth = 60,
            HorizontalAlignment = HAlignment.Right,
            StyleClasses = { "monospace" },
            Modulate = GetProgressColor(data.Reputation),
            Margin = new Thickness(8, 0, 0, 0)
        };

        container.AddChild(prefixLabel);
        container.AddChild(nameLabel);
        container.AddChild(progressLabel);
        container.AddChild(valueLabel);

        AddChild(container);
    }

    /// <summary>
    ///     Creates a progress bar string based on global reputation value.
    ///     -1000 = all empty, 0 = middle, +1000 = all filled
    /// </summary>
    private static string GetProgressBar(int reputation)
    {
        // Map -1000 to +1000 onto 0 to 11 segments
        var normalized = (float)(reputation - MinGlobalRep) / (MaxGlobalRep - MinGlobalRep);
        var filled = (int)Math.Round(normalized * ProgressBarSegments);
        filled = Math.Clamp(filled, 0, ProgressBarSegments);

        return new string(FilledChar, filled) + new string(EmptyChar, ProgressBarSegments - filled);
    }

    /// <summary>
    ///     Gets progress bar color based on global reputation value.
    /// </summary>
    private static Color GetProgressColor(int reputation)
    {
        if (reputation < -400)
            return Color.FromHex("#AA4444"); // Red for very negative
        if (reputation < 0)
            return Color.FromHex("#AA6644"); // Orange-red for negative
        if (reputation == 0)
            return Color.FromHex("#AA8844"); // Amber for neutral
        if (reputation < 400)
            return Color.FromHex("#88AA66"); // Yellow-green for positive
        return Color.FromHex("#66AA66"); // Green for very positive
    }
}
