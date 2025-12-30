using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared.DoAfter;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Crafting.Events;

/// <summary>
/// DoAfter event for disassembling items at a workbench.
/// Uses SimpleDoAfterEvent pattern since it only needs recipe reference.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFDisassembleDoAfterEvent : DoAfterEvent
{
    [DataField(required: true)]
    public ProtoId<CFCraftingPrototype> RecipeId;

    [DataField]
    public NetEntity TargetEntity;

    public CFDisassembleDoAfterEvent()
    {
    }

    public CFDisassembleDoAfterEvent(ProtoId<CFCraftingPrototype> recipeId, NetEntity targetEntity)
    {
        RecipeId = recipeId;
        TargetEntity = targetEntity;
    }

    public override DoAfterEvent Clone()
    {
        return new CFDisassembleDoAfterEvent(RecipeId, TargetEntity);
    }
}
