using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Crafting.Components;

/// <summary>
/// Marks an item as valid solid fuel for a smelting furnace.
/// When consumed, provides heat for a specified duration.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CFSolidFuelComponent : Component
{
    [DataField, AutoNetworkedField]
    public float BurnTime = 30f;

    [DataField, AutoNetworkedField]
    public float HeatMultiplier = 1f;
}
