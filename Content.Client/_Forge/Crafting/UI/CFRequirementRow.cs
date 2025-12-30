using Content.Shared._Forge.Crafting.Requirements;
using Content.Shared._Forge.Crafting.UI;
using Content.Shared.FixedPoint;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._Forge.Crafting.UI;

/// <summary>
/// UI row displaying a crafting requirement with icon, text, and shortfall highlighting.
/// </summary>
public sealed class CFRequirementRow : BoxContainer
{
    [Dependency] private readonly IPrototypeManager _proto = null!;
    [Dependency] private readonly IEntityManager _entManager = null!;

    public CFRequirementRow(CFCraftRequirement requirement, CFRequirementProgress progress = default)
    {
        IoCManager.InjectDependencies(this);

        Orientation = LayoutOrientation.Horizontal;
        Margin = new Thickness(0, 2, 0, 2);

        var iconColor = requirement.GetRequirementColor(_proto);
        Control iconControl;
        var entityView = requirement.GetRequirementEntityView(_proto);

        if (entityView != null)
        {
            iconControl = new EntityPrototypeView
            {
                MinSize = new System.Numerics.Vector2(24, 24),
                SetSize = new System.Numerics.Vector2(24, 24),
                Stretch = SpriteView.StretchMode.Fill,
                Margin = new Thickness(0, 0, 5, 0),
                Modulate = iconColor
            };

            ((EntityPrototypeView) iconControl).SetPrototype(entityView.ID);
        }
        else
        {
            var spriteSystem = _entManager.System<SpriteSystem>();
            var textureSpecifier = requirement.GetRequirementTexture(_proto);
            var iconTexture = textureSpecifier != null
                ? spriteSystem.Frame0(textureSpecifier)
                : null;

            iconTexture ??= spriteSystem.Frame0(
                new SpriteSpecifier.Texture(new ResPath("/Textures/Interface/Nano/placeholder.png")));

            iconControl = new TextureRect
            {
                MinSize = new System.Numerics.Vector2(24, 24),
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                Margin = new Thickness(0, 0, 5, 0),
                Modulate = iconColor,
                Texture = iconTexture
            };
        }

        AddChild(iconControl);

        // Text
        var title = requirement.GetRequirementTitle(_proto);
        var textLabel = new Label
        {
            Text = title,
            VerticalAlignment = VAlignment.Center
        };

        var hasProgress = progress.Required > FixedPoint2.Zero;
        if (hasProgress)
        {
            textLabel.Text = $"{title} ({progress.Available}/{progress.Required})";

            if (progress.Available < progress.Required)
                textLabel.Modulate = Color.Red;
        }

        AddChild(textLabel);
    }
}
