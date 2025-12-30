using Content.Shared.Chemistry.Reagent;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Crafting.Prototypes;

/// <summary>
/// Prototype for smelting/casting recipes.
/// Defines the reagent inputs required (from molten crucible) and the resulting entity.
/// Recipes are only craftable when all required reagents are in molten state.
/// </summary>
[Prototype("CFSmeltingRecipe")]
public sealed class CFSmeltingRecipePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = null!;

    #region Display

    [DataField]
    public string? Name;

    [DataField]
    public string? Description;

    [DataField]
    public ProtoId<CFRecipeCategoryPrototype>? Category;

    [DataField]
    public int Priority;

    #endregion

    #region Requirements

    [DataField(required: true)]
    public List<CFSmeltingReagentRequirement> Reagents = new();

    [DataField]
    public float MinimumCastTemperature;

    #endregion

    #region Result

    [DataField(required: true)]
    public EntProtoId Result;

    [DataField]
    public int ResultCount = 1;

    #endregion

    #region Timing

    [DataField]
    public float? CastTime;

    #endregion
}

/// <summary>
/// Defines a single reagent requirement for a smelting recipe.
/// </summary>
[DataDefinition]
[Serializable, NetSerializable]
public sealed partial class CFSmeltingReagentRequirement
{
    [DataField(required: true)]
    public ProtoId<ReagentPrototype> Reagent;

    [DataField]
    public FixedPoint2 Amount = 10;
}
