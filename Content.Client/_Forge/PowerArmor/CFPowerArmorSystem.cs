using Content.Shared._Forge.PowerArmor;
using Robust.Client.GameObjects;

namespace Content.Client._Forge.PowerArmor;

/// <summary>
///     Client-side Power Armor system handling visuals and sprite updates.
/// </summary>
public sealed class CFPowerArmorSystem : SharedCFPowerArmorSystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CFPowerArmorComponent, AppearanceChangeEvent>(OnAppearanceChanged);
    }

    private void OnAppearanceChanged(Entity<CFPowerArmorComponent> ent, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;

        UpdateSprite((ent, ent.Comp), args.Sprite);
    }

    private void UpdateSprite(Entity<CFPowerArmorComponent> ent, SpriteComponent sprite)
    {
        if (!sprite.LayerMapTryGet(CFPowerArmorVisualLayers.Base, out var baseLayer))
            return;

        // Determine which sprite state to show
        var state = ent.Comp.BaseState;

        // Check if broken
        if (_appearance.TryGetData<bool>(ent, CFPowerArmorVisuals.Broken, out var broken) && broken)
        {
            state = ent.Comp.BrokenState;
            sprite.LayerSetState(baseLayer, state);
            return;
        }

        // Check if open
        var isOpen = false;
        _appearance.TryGetData<bool>(ent, CFPowerArmorVisuals.Open, out isOpen);

        // Check if helmet is off
        var helmetOff = false;
        _appearance.TryGetData<bool>(ent, CFPowerArmorVisuals.HelmetOff, out helmetOff);

        // Select appropriate state
        if (isOpen)
        {
            state = helmetOff ? ent.Comp.OpenHelmetOffState : ent.Comp.OpenState;
        }
        else
        {
            state = helmetOff ? ent.Comp.ClosedHelmetOffState : ent.Comp.BaseState;
        }

        if (state != null)
            sprite.LayerSetState(baseLayer, state);

        // Handle light layer - use appearance data (controlled by toggle action)
        if (sprite.LayerMapTryGet(CFPowerArmorVisualLayers.Light, out var lightLayer))
        {
            var lightOn = false;
            _appearance.TryGetData<bool>(ent, CFPowerArmorVisuals.Light, out lightOn);
            sprite.LayerSetVisible(lightLayer, lightOn);
        }
    }
}
