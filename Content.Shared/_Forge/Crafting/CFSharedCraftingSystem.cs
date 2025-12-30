using Content.Shared._Forge.Crafting.Components;
using Content.Shared._Forge.Crafting.Events;
using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared._Forge.Crafting.UI;
using Content.Shared.Whitelist;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Crafting;

/// <summary>
/// Shared base system for workbench-based crafting.
/// Handles recipe validation, access control, and requirement checking.
/// Server-side implementation handles actual crafting execution.
/// </summary>
public abstract class CFSharedCraftingSystem : EntitySystem
{
    [Dependency] protected readonly IPrototypeManager Proto = null!;
    [Dependency] protected readonly SharedContainerSystem Container = null!;
    [Dependency] private readonly EntityWhitelistSystem _whitelist = null!;

    protected bool CheckWorkbenchAccess(CFCraftingPrototype recipe, EntityUid workbench)
    {
        if (recipe.RequiredWorkbench != null)
        {
            if (!TryComp(workbench, out MetaDataComponent? meta) ||
                meta.EntityPrototype?.ID != recipe.RequiredWorkbench.Value.Id)
            {
                return false;
            }
        }

        if (recipe.WorkbenchWhitelist != null)
        {
            if (!_whitelist.IsValid(recipe.WorkbenchWhitelist, workbench))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Checks if a recipe is unlocked by blueprints in the recipe book container.
    /// </summary>
    protected bool CheckRecipeBookAccess(
        CFCraftingPrototype recipe,
        BaseContainer recipeBookContainer)
    {
        if (recipe.RecipeItem == null && recipe.RecipeWhitelist == null)
            return false;

        foreach (var entity in recipeBookContainer.ContainedEntities)
        {
            if (recipe.RecipeItem != null)
            {
                if (TryComp(entity, out MetaDataComponent? meta) &&
                    meta.EntityPrototype?.ID == recipe.RecipeItem.Value.Id &&
                    TryComp<CFBlueprintComponent>(entity, out var blueprint) &&
                    blueprint.Blueprint.Id == recipe.ID)
                {
                    return true;
                }
            }

            if (recipe.RecipeWhitelist != null &&
                TryComp<CFBlueprintComponent>(entity, out var whitelistBlueprint) &&
                whitelistBlueprint.Blueprint.Id == recipe.ID &&
                _whitelist.IsValid(recipe.RecipeWhitelist, entity))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Checks if all requirements are met for crafting.
    /// </summary>
    protected bool CheckRequirements(
        CFCraftingPrototype recipe,
        HashSet<EntityUid> availableEntities)
    {
        foreach (var req in recipe.Requirements)
        {
            if (!req.CheckRequirement(EntityManager, Proto, availableEntities))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Gets the set of entities available for crafting from the workbench.
    /// Raises CFWorkbenchGetResourcesEvent to allow other systems to provide additional resources.
    /// </summary>
    protected HashSet<EntityUid> GetAvailableEntities(EntityUid workbench, CFWorkbenchComponent? component = null)
    {
        if (!Resolve(workbench, ref component))
            return new HashSet<EntityUid>();

        var ev = new CFWorkbenchGetResourcesEvent();

        if (Container.TryGetContainer(workbench, component.StorageContainerId, out var storage))
        {
            ev.AddResources(storage.ContainedEntities);
        }

        RaiseLocalEvent(workbench, ev);

        return ev.Resources;
    }

    /// <summary>
    /// Gets requirement progress for UI display.
    /// </summary>
    protected List<CFRequirementProgress> GetRequirementProgress(
        CFCraftingPrototype recipe,
        HashSet<EntityUid> availableEntities)
    {
        var progress = new List<CFRequirementProgress>(recipe.Requirements.Count);

        for (var i = 0; i < recipe.Requirements.Count; i++)
        {
            var req = recipe.Requirements[i];
            var available = req.GetAvailableAmount(EntityManager, Proto, availableEntities);
            var required = req.GetRequiredAmount();
            progress.Add(new CFRequirementProgress(i, available, required));
        }

        return progress;
    }

    /// <summary>
    /// Gets the entity prototype ID from an entity's metadata.
    /// </summary>
    protected string GetEntityProtoId(EntityUid entity)
    {
        if (TryComp(entity, out MetaDataComponent? meta) && meta.EntityPrototype != null)
            return meta.EntityPrototype.ID;

        return string.Empty;
    }
}
