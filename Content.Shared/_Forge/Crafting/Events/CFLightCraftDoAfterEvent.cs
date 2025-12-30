using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared.DoAfter;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Crafting.Events;

/// <summary>
/// DoAfter event for light crafting (InteractUsing-based).
/// Contains recipe and step information for processing on completion.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFLightCraftDoAfterEvent : DoAfterEvent
{
    [DataField(required: true)]
    public ProtoId<CFLightCraftingPrototype> RecipeId;

    [DataField]
    public CFLightCraftStep Step = new();

    [DataField]
    public bool Swapped;

    public CFLightCraftDoAfterEvent()
    {
    }

    public CFLightCraftDoAfterEvent(ProtoId<CFLightCraftingPrototype> recipeId, CFLightCraftStep step, bool swapped)
    {
        RecipeId = recipeId;
        Step = step;
        Swapped = swapped;
    }

    public override DoAfterEvent Clone()
    {
        var stepCopy = new CFLightCraftStep
        {
            FirstIngredient = Step.FirstIngredient,
            SecondIngredient = Step.SecondIngredient,
            FirstIsTag = Step.FirstIsTag,
            SecondIsTag = Step.SecondIsTag,
            AmountFirst = Step.AmountFirst,
            AmountSecond = Step.AmountSecond,
            KeepFirst = Step.KeepFirst,
            KeepSecond = Step.KeepSecond,
            ExactFirst = Step.ExactFirst,
            ExactSecond = Step.ExactSecond,
            Time = Step.Time
        };

        return new CFLightCraftDoAfterEvent(RecipeId, stepCopy, Swapped);
    }
}
