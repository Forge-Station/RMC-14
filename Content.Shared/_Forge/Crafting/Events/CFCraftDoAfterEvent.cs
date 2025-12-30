using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared.DoAfter;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Crafting.Events;

/// <summary>
/// DoAfter event for workbench-based crafting.
/// Triggered when crafting completes successfully.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFCraftDoAfterEvent : DoAfterEvent
{
    [DataField(required: true)]
    public ProtoId<CFCraftingPrototype> RecipeId;

    public CFCraftDoAfterEvent()
    {
    }

    public CFCraftDoAfterEvent(ProtoId<CFCraftingPrototype> recipeId)
    {
        RecipeId = recipeId;
    }

    public override DoAfterEvent Clone()
    {
        return new CFCraftDoAfterEvent(RecipeId);
    }
}
