using System.Numerics;
using Content.Shared._Forge.Factions;
using Content.Shared.StatusIcon;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._Forge.Factions.UI;

/// <summary>
///     A row displaying a faction member with their job and reputation.
///     Format: [> [icon] Name    ▓▓▓▓▓▓░░░░░  [+25]]
///     Job icon shows tooltip with job title on hover.
/// </summary>
public sealed class CFFactionMemberRow : Control
{
    // Progress bar characters (same as CFSpecialFactionRow)
    private const char FilledChar = '▓';
    private const char EmptyChar = '░';
    private const int ProgressBarSegments = 11; // Match 11 reputation levels

    public CFFactionMemberRow(CFFactionMemberData data)
    {
        var protoManager = IoCManager.Resolve<IPrototypeManager>();
        var entManager = IoCManager.Resolve<IEntityManager>();
        var spriteSystem = entManager.System<SpriteSystem>();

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
        container.AddChild(prefixLabel);

        // Job icon with tooltip (if available)
        // Wrap in ContainerButton for proper tooltip mouse event handling
        if (data.JobIcon != null && protoManager.TryIndex<JobIconPrototype>(data.JobIcon.Value, out var jobIcon))
        {
            var icon = new TextureRect
            {
                TextureScale = new Vector2(2, 2),
                VerticalAlignment = VAlignment.Center,
                Texture = spriteSystem.Frame0(jobIcon.Icon),
                MinSize = new Vector2(20, 20)
            };

            // Wrap icon in a ContainerButton for tooltip support (TextureRect alone doesn't handle hover)
            var iconButton = new ContainerButton
            {
                VerticalAlignment = VAlignment.Center,
                Margin = new Thickness(0, 0, 4, 0)
            };
            iconButton.AddChild(icon);

            // Add tooltip with job title to the button wrapper
            if (!string.IsNullOrEmpty(data.JobTitle))
            {
                var tooltipMsg = new FormattedMessage();
                tooltipMsg.AddText(data.JobTitle);
                var tooltip = new Tooltip();
                tooltip.SetMessage(tooltipMsg);
                iconButton.TooltipDelay = 0;
                iconButton.TooltipSupplier = _ => tooltip;
            }

            container.AddChild(iconButton);
        }

        // Name only (job title is in icon tooltip)
        var nameLabel = new Label
        {
            Text = data.Name,
            HorizontalExpand = true,
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#AAAAAA")
        };
        container.AddChild(nameLabel);

        // Progress bar (fixed width for alignment)
        var progressLabel = new Label
        {
            Text = GetProgressBar(data.Reputation),
            MinWidth = 100,
            HorizontalAlignment = HAlignment.Right,
            StyleClasses = { "monospace" },
            Modulate = GetProgressColor(data.Reputation),
            Margin = new Thickness(8, 0, 0, 0)
        };
        container.AddChild(progressLabel);

        // Numeric value (fixed width for alignment)
        var valueLabel = new Label
        {
            Text = $"[{(data.Reputation >= 0 ? "+" : "")}{data.Reputation}]",
            MinWidth = 55,
            HorizontalAlignment = HAlignment.Right,
            StyleClasses = { "monospace" },
            Modulate = GetProgressColor(data.Reputation),
            Margin = new Thickness(8, 0, 0, 0)
        };
        container.AddChild(valueLabel);

        AddChild(container);
    }

    /// <summary>
    ///     Creates a progress bar string based on reputation value.
    ///     -100 = all empty, 0 = middle, +100 = all filled
    /// </summary>
    private static string GetProgressBar(int reputation)
    {
        // Map -100 to +100 onto 0 to 11 segments
        var normalized = (reputation + 100) / 200f;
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
}
