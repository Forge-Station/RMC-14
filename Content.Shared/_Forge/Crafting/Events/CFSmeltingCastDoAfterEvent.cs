using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared.DoAfter;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Crafting.Events;

/// <summary>
/// DoAfter event for smelting furnace casting.
/// Triggered when casting completes successfully.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFSmeltingCastDoAfterEvent : DoAfterEvent
{
    [DataField(required: true)]
    public ProtoId<CFSmeltingRecipePrototype> RecipeId;

    public CFSmeltingCastDoAfterEvent()
    {
    }

    public CFSmeltingCastDoAfterEvent(ProtoId<CFSmeltingRecipePrototype> recipeId)
    {
        RecipeId = recipeId;
    }

    public override DoAfterEvent Clone()
    {
        return new CFSmeltingCastDoAfterEvent(RecipeId);
    }
}
