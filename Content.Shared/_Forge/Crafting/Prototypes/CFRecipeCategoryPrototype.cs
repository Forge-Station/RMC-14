using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Crafting.Prototypes;

/// <summary>
/// Prototype for crafting recipe categories used for UI grouping and sorting.
/// </summary>
[Prototype("CFRecipeCategory")]
public sealed class CFRecipeCategoryPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = string.Empty;

    [DataField(required: true)]
    public LocId Name = string.Empty;

    [DataField]
    public int Priority;
}
