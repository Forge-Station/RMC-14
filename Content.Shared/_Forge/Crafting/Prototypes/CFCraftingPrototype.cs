using Content.Shared._Forge.Crafting.Requirements;
using Content.Shared.Roles;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Crafting.Prototypes;

/// <summary>
/// Prototype for workbench-based crafting recipes.
/// Supports requirements (including non-consumable tool requirements), job/faction restrictions, and recipe book mechanics.
/// </summary>
[Prototype("CFCraftingRecipe")]
public sealed class CFCraftingPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = null!;

    #region Recipe Book

    [DataField]
    public EntProtoId? RecipeItem;

    [DataField]
    public EntityWhitelist? RecipeWhitelist;

    #endregion

    #region Categorization

    [DataField]
    public ProtoId<CFRecipeCategoryPrototype>? Category;

    [DataField]
    public int Priority;

    #endregion

    #region Requirements

    [DataField]
    public List<CFCraftRequirement> Requirements = new();

    #endregion

    #region Conditions

    [DataField]
    public List<CFCraftCondition> Conditions = new();

    #endregion

    #region Access Control

    [DataField]
    public EntProtoId? RequiredWorkbench;

    [DataField]
    public EntityWhitelist? WorkbenchWhitelist;

    [DataField]
    public List<ProtoId<JobPrototype>> AvailableJobs = new();

    [DataField]
    public List<ProtoId<DepartmentPrototype>> AvailableFaction = new();

    #endregion

    #region Result

    [DataField(required: true)]
    public EntProtoId Result;

    [DataField]
    public int ResultCount = 1;

    #endregion

    #region Timing & Disassembly

    [DataField]
    public float CraftTime = 2f;

    [DataField]
    public float DisassembleChance = 1f;

    [DataField]
    public SoundSpecifier? CraftSound;

    #endregion
}
