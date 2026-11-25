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
///     A two-line row displaying a squad with its members' job icons.
///     Line 1: [> SquadName ────────── MemberCount]
///     Line 2: [  ►[icon] [icon] [icon]...]
///     Job icons show tooltips with member name and job title on hover.
/// </summary>
public sealed class CFFactionSquadRow : Control
{
    public CFFactionSquadRow(CFFactionSquadData data)
    {
        var protoManager = IoCManager.Resolve<IPrototypeManager>();
        var entManager = IoCManager.Resolve<IEntityManager>();
        var spriteSystem = entManager.System<SpriteSystem>();

        var container = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            HorizontalExpand = true
        };

        // Line 1: > SquadName ────────── MemberCount
        var line1 = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            HorizontalExpand = true
        };

        // Terminal prefix >
        line1.AddChild(new Label
        {
            Text = "> ",
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#3A5A3A")
        });

        // Squad name
        line1.AddChild(new Label
        {
            Text = data.Name,
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#66AA66")
        });

        // Dashed line filler
        line1.AddChild(new Label
        {
            Text = " ────────────────────────────────────────────",
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#3A5A3A"),
            HorizontalExpand = true,
            ClipText = true
        });

        // Member count (just the number)
        line1.AddChild(new Label
        {
            Text = data.MemberCount.ToString(),
            StyleClasses = { "monospace" },
            Modulate = Color.FromHex("#AA8844"),
            MinWidth = 30,
            HorizontalAlignment = HAlignment.Right
        });

        container.AddChild(line1);

        // Line 2: Icons row
        var line2 = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            Margin = new Thickness(0, 2, 0, 0)
        };

        // Indent spacer to align with squad name
        line2.AddChild(new Control { MinWidth = 16 });

        // Add member icons (leader is always first in the list)
        foreach (var member in data.Members)
        {
            // Leader indicator ►
            if (member.IsLeader)
            {
                line2.AddChild(new Label
                {
                    Text = "►",
                    StyleClasses = { "monospace" },
                    Modulate = Color.FromHex("#66AA66"),
                    VerticalAlignment = VAlignment.Center,
                    Margin = new Thickness(0, 0, 2, 0)
                });
            }

            // Job icon with tooltip
            var iconContainer = CreateMemberIcon(member, protoManager, spriteSystem);
            line2.AddChild(iconContainer);
        }

        container.AddChild(line2);
        AddChild(container);
    }

    private static Control CreateMemberIcon(
        CFFactionSquadMemberIconData member,
        IPrototypeManager protoManager,
        SpriteSystem spriteSystem)
    {
        // Default placeholder if no icon
        if (member.JobIcon == null || !protoManager.TryIndex<JobIconPrototype>(member.JobIcon.Value, out var jobIcon))
        {
            // Return a simple placeholder
            var placeholder = new Label
            {
                Text = "[ ]",
                StyleClasses = { "monospace" },
                Modulate = Color.FromHex("#3A5A3A"),
                VerticalAlignment = VAlignment.Center,
                Margin = new Thickness(2, 0)
            };

            // Add tooltip even for placeholder
            AddMemberTooltip(placeholder, member);
            return placeholder;
        }

        // Create icon
        var icon = new TextureRect
        {
            TextureScale = new Vector2(1.5f, 1.5f),
            VerticalAlignment = VAlignment.Center,
            Texture = spriteSystem.Frame0(jobIcon.Icon),
            MinSize = new Vector2(20, 20)
        };

        // Wrap in ContainerButton for tooltip support
        var iconButton = new ContainerButton
        {
            VerticalAlignment = VAlignment.Center,
            Margin = new Thickness(2, 0)
        };
        iconButton.AddChild(icon);

        AddMemberTooltip(iconButton, member);

        return iconButton;
    }

    private static void AddMemberTooltip(Control control, CFFactionSquadMemberIconData member)
    {
        var tooltipMsg = new FormattedMessage();

        // Leader indicator
        if (member.IsLeader)
        {
            tooltipMsg.PushColor(Color.FromHex("#66AA66"));
            tooltipMsg.AddText(Loc.GetString("cf-faction-terminal-squad-leader"));
            tooltipMsg.Pop();
            tooltipMsg.AddText("\n");
        }

        // Member name
        tooltipMsg.PushColor(Color.FromHex("#AAAAAA"));
        tooltipMsg.AddText(member.Name);
        tooltipMsg.Pop();

        // Job title
        if (!string.IsNullOrEmpty(member.JobTitle))
        {
            tooltipMsg.AddText("\n");
            tooltipMsg.PushColor(Color.FromHex("#888888"));
            tooltipMsg.AddText(member.JobTitle);
            tooltipMsg.Pop();
        }

        var tooltip = new Tooltip();
        tooltip.SetMessage(tooltipMsg);
        control.TooltipDelay = 0;
        control.TooltipSupplier = _ => tooltip;
    }
}
