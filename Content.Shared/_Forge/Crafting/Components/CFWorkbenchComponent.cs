using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Crafting.Components;

/// <summary>
/// Component for workbench entities that allow crafting through BUI.
/// Contains two containers: one for resources/ingredients, one for recipe blueprints.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CFWorkbenchComponent : Component
{
    [DataField]
    public string StorageContainerId = "cf_workbench_storage";

    [DataField]
    public string RecipesContainerId = "cf_workbench_recipes";

    [DataField, AutoNetworkedField]
    public float CraftSpeed = 1f;

    [DataField]
    public SoundSpecifier? CraftSound;

    [DataField]
    public EntityWhitelist? StorageWhitelist;

    [DataField]
    public EntityWhitelist? RecipeWhitelist;

    [DataField]
    public List<EntProtoId> BuiltinBlueprints = new();

    [DataField]
    public ProtoId<CFCraftingPrototype>? SelectedRecipe;

    [DataField, AutoNetworkedField]
    public EntityUid? ActiveUser;
}
