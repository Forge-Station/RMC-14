using Content.Shared._Forge.Crafting.Prototypes;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Crafting.Components;

/// <summary>
/// Component for blueprint items that unlock specific crafting recipes.
/// Blueprints must be placed in the workbench recipe book container to enable crafting.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CFBlueprintComponent : Component
{
    [DataField(required: true)]
    public ProtoId<CFCraftingPrototype> Blueprint;

    [DataField]
    public bool InfiniteUses;

    [DataField]
    public bool LockedInWorkbench;

    [DataField]
    public int MaxUses = 12;

    [DataField]
    public int UsesRemaining = -1;

    [DataField]
    public int Generation = 0;
}
