using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Crafting.Components;

/// <summary>
/// Marks an item as smeltable in a smelting furnace.
/// When smelted, the item's solution contents are transferred to the furnace crucible.
/// Typically used on metal shavings produced by the recycler.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CFSmeltableComponent : Component
{
    [DataField, AutoNetworkedField]
    public string SolutionName = "reagent";

    [DataField, AutoNetworkedField]
    public bool ConsumeOnSmelt = true;

    [DataField, AutoNetworkedField]
    public float RecoveryRate = 1.0f;

    [DataField, AutoNetworkedField]
    public float MinimumSmeltTemperature;

    public float AccumulatedSmeltVolume;
}
