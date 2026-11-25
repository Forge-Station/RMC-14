using System.Numerics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Localization;
using static Robust.Client.UserInterface.Controls.BoxContainer;

namespace Content.Client._Forge.Squads;

/// <summary>
///     Popup window for squad invite.
///     Shows inviter name and squad name with Accept/Deny buttons.
/// </summary>
public sealed class CFSquadInviteWindow : DefaultWindow
{
    public Button DenyButton { get; }
    public Button AcceptButton { get; }

    private readonly RichTextLabel _messageLabel;

    public CFSquadInviteWindow()
    {
        Title = Loc.GetString("cf-squad-invite-title");
        MinSize = new Vector2(350, 120);

        _messageLabel = new RichTextLabel
        {
            HorizontalExpand = true,
            Margin = new Thickness(10, 10, 10, 10)
        };

        AcceptButton = new Button
        {
            Text = Loc.GetString("cf-squad-invite-accept"),
            MinWidth = 80
        };

        DenyButton = new Button
        {
            Text = Loc.GetString("cf-squad-invite-deny"),
            MinWidth = 80
        };

        var buttonBox = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalAlignment = HAlignment.Center,
            Margin = new Thickness(0, 0, 0, 10),
            Children =
            {
                AcceptButton,
                new Control { MinSize = new Vector2(20, 0) },
                DenyButton
            }
        };

        var layout = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            Children =
            {
                _messageLabel,
                buttonBox
            }
        };

        Contents.AddChild(layout);
    }

    public void UpdateState(string inviterName, string squadName)
    {
        _messageLabel.SetMessage(Loc.GetString("cf-squad-invite-message",
            ("inviter", inviterName),
            ("squad", squadName)));
    }
}
