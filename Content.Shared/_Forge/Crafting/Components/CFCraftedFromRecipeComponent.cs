using Content.Shared._Forge.Crafting.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Crafting.Components;

/// <summary>
/// Marks an entity as having been crafted from a specific <see cref="CFCraftingPrototype"/>.
/// Used to make disassembly deterministic when multiple recipes can produce the same result.
/// </summary>
[RegisterComponent]
public sealed partial class CFCraftedFromRecipeComponent : Component
{
    [DataField(required: true)]
    public ProtoId<CFCraftingPrototype> RecipeId;
}

