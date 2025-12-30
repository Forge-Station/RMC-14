using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Crafting.Prototypes;

/// <summary>
/// Prototype for light crafting recipes (InteractUsing-based crafting without workbench).
/// Combines two entities to produce results.
/// </summary>
[Prototype("CFLightCraftingRecipe")]
public sealed class CFLightCraftingPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = null!;

    [DataField("step", required: true)]
    public CFLightCraftStep Step = new();

    [DataField(required: true)]
    public List<EntProtoId> Results = new();
}

[DataDefinition, Serializable, NetSerializable]
public sealed partial class CFLightCraftStep
{
    [DataField(required: true)]
    public string FirstIngredient = string.Empty;

    [DataField(required: true)]
    public string SecondIngredient = string.Empty;

    [DataField]
    public bool FirstIsTag;

    [DataField]
    public bool SecondIsTag;

    [DataField]
    public int AmountFirst = 1;

    [DataField]
    public int AmountSecond = 1;

    [DataField]
    public bool KeepFirst;

    [DataField]
    public bool KeepSecond;

    [DataField]
    public bool ExactFirst = true;

    [DataField]
    public bool ExactSecond = true;

    [DataField]
    public float Time = 2f;
}
