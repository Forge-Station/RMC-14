using Content.Shared._Forge.Crafting.Components;
using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared.Stacks;
using Content.Shared.Tag;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Crafting;

/// <summary>
/// Shared base system for light crafting (InteractUsing-based crafting without workbench).
/// Handles recipe matching and ingredient validation.
/// Server-side implementation handles actual crafting execution.
/// </summary>
public abstract class CFSharedLightCraftingSystem : EntitySystem
{
    [Dependency] protected readonly IPrototypeManager Proto = null!;
    [Dependency] private readonly TagSystem _tag = null!;
    [Dependency] protected readonly SharedStackSystem StackSystem = null!;

    private readonly Dictionary<string, List<CFLightCraftingPrototype>> _recipesByInput = new();
    private readonly HashSet<string> _allTags = new();

    private readonly List<string> _targetKeys = new();
    private readonly List<string> _usedKeys = new();
    private readonly HashSet<CFLightCraftingPrototype> _candidates = new();
    private readonly Stack<string> _parentStack = new();
    private readonly HashSet<string> _visitedParents = new();

    public override void Initialize()
    {
        base.Initialize();
        CacheLightPrototypes();
        CacheAllTags();

        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<CFLightCraftingPrototype>())
            CacheLightPrototypes();

        if (args.WasModified<TagPrototype>())
            CacheAllTags();
    }

    private void CacheLightPrototypes()
    {
        _recipesByInput.Clear();
        foreach (var proto in Proto.EnumeratePrototypes<CFLightCraftingPrototype>())
        {
            var step = proto.Step;
            AddRecipeToCache(step.FirstIngredient, proto);
            AddRecipeToCache(step.SecondIngredient, proto);
        }
    }

    private void AddRecipeToCache(string key, CFLightCraftingPrototype recipe)
    {
        if (!_recipesByInput.TryGetValue(key, out var list))
        {
            list = new List<CFLightCraftingPrototype>();
            _recipesByInput[key] = list;
        }
        if (!list.Contains(recipe))
        {
            list.Add(recipe);
        }
    }

    private void CacheAllTags()
    {
        _allTags.Clear();
        foreach (var tag in Proto.EnumeratePrototypes<TagPrototype>())
        {
            _allTags.Add(tag.ID);
        }
    }

    /// <summary>
    /// Tries to find a matching light crafting recipe for the given target and used entities.
    /// </summary>
    protected bool TryFindRecipe(
        EntityUid target,
        EntityUid used,
        out CFLightCraftingPrototype? recipe,
        out bool swapped)
    {
        recipe = null;
        swapped = false;

        if (!HasComp<CFCraftableComponent>(target) || !HasComp<CFCraftableComponent>(used))
            return false;

        _targetKeys.Clear();
        GetEntityKeys(target, _targetKeys);

        _usedKeys.Clear();
        GetEntityKeys(used, _usedKeys);

        _candidates.Clear();
        foreach (var key in _targetKeys)
        {
            if (_recipesByInput.TryGetValue(key, out var list))
            {
                foreach (var r in list)
                {
                    _candidates.Add(r);
                }
            }
        }
        foreach (var key in _usedKeys)
        {
            if (_recipesByInput.TryGetValue(key, out var list))
            {
                foreach (var r in list)
                {
                    _candidates.Add(r);
                }
            }
        }

        foreach (var proto in _candidates)
        {
            if (MatchesStep(proto.Step, target, used, false))
            {
                if (CheckStackAmounts(proto.Step, target, used, false))
                {
                    recipe = proto;
                    swapped = false;
                    return true;
                }
            }

            if (MatchesStep(proto.Step, target, used, true))
            {
                if (CheckStackAmounts(proto.Step, target, used, true))
                {
                    recipe = proto;
                    swapped = true;
                    return true;
                }
            }
        }

        return false;
    }

    private void GetEntityKeys(EntityUid entity, List<string> keys)
    {
        var protoId = GetEntityProtoId(entity);
        if (!string.IsNullOrEmpty(protoId))
        {
            keys.Add(protoId);
            if (Proto.TryIndex<EntityPrototype>(protoId, out var proto) && proto.Parents != null)
            {
                _parentStack.Clear();
                _visitedParents.Clear();

                foreach (var parent in proto.Parents)
                {
                    _parentStack.Push(parent);
                }

                while (_parentStack.Count > 0)
                {
                    var parent = _parentStack.Pop();
                    if (_visitedParents.Add(parent))
                    {
                        keys.Add(parent);
                        if (Proto.TryIndex<EntityPrototype>(parent, out var p) && p.Parents != null)
                        {
                            foreach (var grandParent in p.Parents)
                            {
                                _parentStack.Push(grandParent);
                            }
                        }
                    }
                }
            }
        }

        if (TryComp<TagComponent>(entity, out var tagComp))
        {
            foreach (var tag in tagComp.Tags)
            {
                keys.Add(tag);
            }
        }
    }

    /// <summary>
    /// Checks if entities match a recipe step's ingredient requirements.
    /// </summary>
    private bool MatchesStep(CFLightCraftStep step, EntityUid target, EntityUid used, bool swapped)
    {
        var firstEntity = swapped ? used : target;
        var secondEntity = swapped ? target : used;

        var firstMatches = MatchesIngredient(
            firstEntity,
            step.FirstIngredient,
            step.FirstIsTag,
            step.ExactFirst);

        var secondMatches = MatchesIngredient(
            secondEntity,
            step.SecondIngredient,
            step.SecondIsTag,
            step.ExactSecond);

        return firstMatches && secondMatches;
    }

    /// <summary>
    /// Checks if an entity matches an ingredient specification.
    /// </summary>
    private bool MatchesIngredient(EntityUid entity, string ingredient, bool isTag, bool exact)
    {
        if (isTag)
        {
            return _allTags.Contains(ingredient) && _tag.HasTag(entity, ingredient);
        }

        var entityProtoId = GetEntityProtoId(entity);

        if (exact)
            return entityProtoId == ingredient;

        return IsEqualOrHasParent(entityProtoId, ingredient);
    }

    /// <summary>
    /// Checks if stack amounts are sufficient for the recipe.
    /// </summary>
    private bool CheckStackAmounts(CFLightCraftStep step, EntityUid target, EntityUid used, bool swapped)
    {
        var firstEntity = swapped ? used : target;
        var secondEntity = swapped ? target : used;

        if (step.AmountFirst > 1)
        {
            if (!TryComp<StackComponent>(firstEntity, out var stack) || stack.Count < step.AmountFirst)
                return false;
        }

        if (step.AmountSecond > 1)
        {
            if (!TryComp<StackComponent>(secondEntity, out var stack) || stack.Count < step.AmountSecond)
                return false;
        }

        return true;
    }

    /// <summary>
    /// Checks if a prototype ID matches or has the target as a parent.
    /// </summary>
    private bool IsEqualOrHasParent(string entityProtoId, string targetIngredient)
    {
        var toCheck = new Stack<string>();
        var visited = new HashSet<string>();

        toCheck.Push(entityProtoId);

        while (toCheck.Count > 0)
        {
            var current = toCheck.Pop();

            if (current == targetIngredient)
                return true;

            if (!visited.Add(current))
                continue;

            if (!Proto.TryIndex<EntityPrototype>(current, out var proto) || proto.Parents == null)
                continue;

            foreach (var parentId in proto.Parents)
            {
                if (!visited.Contains(parentId))
                    toCheck.Push(parentId);
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the entity prototype ID from an entity's metadata.
    /// </summary>
    private string GetEntityProtoId(EntityUid entity)
    {
        if (TryComp(entity, out MetaDataComponent? meta) && meta.EntityPrototype != null)
            return meta.EntityPrototype.ID;

        return string.Empty;
    }
}
