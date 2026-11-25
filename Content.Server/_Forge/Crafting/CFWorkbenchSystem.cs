using System.Linq;
using System.Numerics;
using Content.Shared.Destructible;
using Content.Server.DoAfter;
using Content.Server.Popups;
using Content.Shared._Forge.Crafting;
using Content.Shared._Forge.Crafting.Components;
using Content.Shared._Forge.Crafting.Events;
using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared._Forge.Crafting.Requirements;
using Content.Shared._Forge.Crafting.UI;
using Content.Shared._Forge.Special;
using Content.Shared._Forge.Special.Modifiers;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Stacks;
using Content.Shared.Whitelist;
using Content.Shared.DoAfter;
using Content.Shared.Mind.Components;
using Content.Shared.Roles.Jobs;
using Content.Shared.Popups;
using Content.Shared.UserInterface;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Prototypes;
using Robust.Server.Audio;
using Robust.Server.GameObjects;
using Robust.Shared.Containers;
using Robust.Shared.Random;

namespace Content.Server._Forge.Crafting;

/// <summary>
/// Server system for workbench-based crafting.
/// Handles BUI state management, crafting execution, and disassembly.
/// </summary>
public sealed class CFWorkbenchSystem : CFSharedCraftingSystem
{
    [Dependency] private readonly AudioSystem _audio = null!;
    [Dependency] private readonly DoAfterSystem _doAfter = null!;
    [Dependency] private readonly PopupSystem _popup = null!;
    [Dependency] private readonly UserInterfaceSystem _ui = null!;
    [Dependency] private readonly SharedTransformSystem _transform = null!;
    [Dependency] private readonly IRobustRandom _random = null!;
    [Dependency] private readonly SharedJobSystem _jobs = null!;
    [Dependency] private readonly SharedHandsSystem _hands = null!;
    [Dependency] private readonly EntityWhitelistSystem _whitelist = null!;
    [Dependency] private readonly SharedStackSystem _stack = null!;
    [Dependency] private readonly MobStateSystem _mobState = null!;

    private List<CFCraftingPrototype> _sortedRecipes = new();
    private readonly HashSet<EntityUid> _queuedUiUpdates = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CFWorkbenchComponent, EntInsertedIntoContainerMessage>(OnContainerChanged);
        SubscribeLocalEvent<CFWorkbenchComponent, EntRemovedFromContainerMessage>(OnContainerChanged);

        SubscribeLocalEvent<CFWorkbenchComponent, BeforeActivatableUIOpenEvent>(OnBeforeUIOpen);
        Subs.BuiEvents<CFWorkbenchComponent>(CFWorkbenchUiKey.Key,
            subs =>
            {
                subs.Event<CFWorkbenchCraftMessage>(OnCraftMessage);
                subs.Event<CFWorkbenchSelectRecipeMessage>(OnSelectRecipeMessage);
                subs.Event<CFWorkbenchDisassembleMessage>(OnDisassembleMessage);
                subs.Event<CFWorkbenchInsertMessage>(OnInsertMessage);
                subs.Event<CFWorkbenchRemoveMessage>(OnRemoveMessage);
            });

        SubscribeLocalEvent<CFWorkbenchComponent, CFCraftDoAfterEvent>(OnCraftFinished);
        SubscribeLocalEvent<CFWorkbenchComponent, CFDisassembleDoAfterEvent>(OnDisassembleFinished);

        SubscribeLocalEvent<CFWorkbenchComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<CFWorkbenchComponent, InteractUsingEvent>(OnInteractUsing);
        SubscribeLocalEvent<CFWorkbenchComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<CFWorkbenchComponent, DestructionEventArgs>(OnDestroyed);
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);

        RebuildSortedRecipeList();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_queuedUiUpdates.Count == 0)
            return;

        var toUpdate = _queuedUiUpdates.ToArray();
        _queuedUiUpdates.Clear();

        foreach (var uid in toUpdate)
        {
            if (!TryComp(uid, out CFWorkbenchComponent? comp))
                continue;

            UpdateUIState((uid, comp), GetActiveUiUser(uid));
        }
    }

    private void OnMapInit(Entity<CFWorkbenchComponent> ent, ref MapInitEvent args)
    {
        Container.EnsureContainer<Container>(ent.Owner, ent.Comp.StorageContainerId);
        Container.EnsureContainer<Container>(ent.Owner, ent.Comp.RecipesContainerId);

        InsertBuiltinBlueprints(ent);
    }

    private void InsertBuiltinBlueprints(Entity<CFWorkbenchComponent> workbench)
    {
        if (workbench.Comp.BuiltinBlueprints.Count == 0)
            return;

        if (!Container.TryGetContainer(workbench.Owner, workbench.Comp.RecipesContainerId, out var recipeBook))
            return;

        var existingRecipeIds = new HashSet<string>();
        foreach (var existing in recipeBook.ContainedEntities)
        {
            if (TryComp(existing, out CFBlueprintComponent? blueprint))
                existingRecipeIds.Add(blueprint.Blueprint.Id);
        }

        var coords = Transform(workbench.Owner).Coordinates;

        foreach (var blueprintProto in workbench.Comp.BuiltinBlueprints)
        {
            var blueprintEntity = Spawn(blueprintProto, coords);

            if (!TryComp(blueprintEntity, out CFBlueprintComponent? blueprint))
            {
                QueueDel(blueprintEntity);
                continue;
            }

            if (existingRecipeIds.Contains(blueprint.Blueprint.Id))
            {
                QueueDel(blueprintEntity);
                continue;
            }

            blueprint.InfiniteUses = true;
            blueprint.LockedInWorkbench = true;

            blueprint.MaxUses = Math.Max(blueprint.MaxUses, 1);
            blueprint.UsesRemaining = blueprint.UsesRemaining <= 0 ? blueprint.MaxUses : blueprint.UsesRemaining;

            Dirty(blueprintEntity, blueprint);

            if (!Container.CanInsert(blueprintEntity, recipeBook))
            {
                QueueDel(blueprintEntity);
                continue;
            }

            Container.Insert(blueprintEntity, recipeBook);
            existingRecipeIds.Add(blueprint.Blueprint.Id);
        }
    }

    private void OnShutdown(Entity<CFWorkbenchComponent> ent, ref ComponentShutdown args)
    {
        DumpContents(ent);
    }

    private void OnDestroyed(Entity<CFWorkbenchComponent> ent, ref DestructionEventArgs args)
    {
        DumpContents(ent);
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        var prototypesChanged = args.WasModified<CFCraftingPrototype>() ||
                                args.WasModified<CFRecipeCategoryPrototype>() ||
                                args.WasModified<EntityPrototype>();

        if (!prototypesChanged)
            return;

        RebuildSortedRecipeList();

        var query = EntityQueryEnumerator<CFWorkbenchComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            UpdateUIState((uid, comp), GetActiveUiUser(uid));
        }
    }

    private void RebuildSortedRecipeList()
    {
        _sortedRecipes = Proto.EnumeratePrototypes<CFCraftingPrototype>()
            .OrderByDescending(GetCategoryPriority)
            .ThenByDescending(proto => proto.Priority)
            .ThenBy(proto => proto.ID)
            .ToList();
    }

    private int GetCategoryPriority(CFCraftingPrototype proto)
    {
        if (proto.Category != null && Proto.TryIndex(proto.Category.Value, out var category))
            return category.Priority;

        return 0;
    }

    private void DumpContents(Entity<CFWorkbenchComponent> ent)
    {
        DumpContainerContents(ent.Owner, ent.Comp.StorageContainerId);
        DumpContainerContents(ent.Owner, ent.Comp.RecipesContainerId);
    }

    private void DumpContainerContents(EntityUid workbench, string containerId)
    {
        if (!Container.TryGetContainer(workbench, containerId, out var container))
            return;

        var dropCoords = Transform(workbench).Coordinates;

        foreach (var item in container.ContainedEntities.ToArray())
        {
            Container.Remove(item, container);

            if (TryComp(item, out CFBlueprintComponent? blueprint) && blueprint.LockedInWorkbench)
            {
                QueueDel(item);
                continue;
            }

            _transform.SetCoordinates(item, dropCoords);
        }
    }

    private EntityUid? GetActiveUiUser(EntityUid workbench)
    {
        if (!TryComp(workbench, out ActivatableUIComponent? activatable))
            return null;

        if (!activatable.SingleUser)
            return null;

        return activatable.CurrentSingleUser;
    }

    private void OnContainerChanged<T>(Entity<CFWorkbenchComponent> ent, ref T args)
    {
        QueueUiUpdate(ent.Owner);
    }

    private void OnBeforeUIOpen(Entity<CFWorkbenchComponent> ent, ref BeforeActivatableUIOpenEvent args)
    {
        UpdateUIState(ent, args.User);
    }

    private void OnSelectRecipeMessage(Entity<CFWorkbenchComponent> ent, ref CFWorkbenchSelectRecipeMessage args)
    {
        if (ent.Comp.SelectedRecipe != args.Recipe)
        {
            ent.Comp.SelectedRecipe = args.Recipe;
            UpdateUIState(ent, args.Actor);
        }
    }

    private void OnCraftMessage(Entity<CFWorkbenchComponent> ent, ref CFWorkbenchCraftMessage args)
    {
        if (args.Actor is not { Valid: true } user)
            return;

        if (!Proto.TryIndex(args.Recipe, out var recipe))
            return;

        if (!CanCraft(ent, recipe, user, out _))
        {
            _popup.PopupEntity(Loc.GetString("cf-workbench-cant-craft"), ent.Owner, user, PopupType.MediumCaution);
            return;
        }

        StartCraft(ent, user, recipe);
    }

    private void OnDisassembleMessage(Entity<CFWorkbenchComponent> ent, ref CFWorkbenchDisassembleMessage args)
    {
        if (args.Actor is not { Valid: true } user)
            return;

        if (!Proto.TryIndex(args.Recipe, out var recipe))
            return;

        var targetEntity = GetEntity(args.TargetEntity);
        if (!targetEntity.Valid)
            return;

        StartDisassemble(ent, user, recipe, targetEntity);
    }

    private void OnInsertMessage(Entity<CFWorkbenchComponent> ent, ref CFWorkbenchInsertMessage args)
    {
        if (args.Actor is not { Valid: true } user)
            return;

        if (!TryComp<HandsComponent>(user, out var hands))
            return;

        var held = _hands.GetActiveItem((user, hands));
        if (held == null)
        {
            _popup.PopupEntity(Loc.GetString("cf-workbench-no-held"), ent.Owner, user, PopupType.SmallCaution);
            return;
        }

        if (!TryInsertItem(ent, user, held.Value, args.IntoRecipes, (user, hands)))
            return;

        QueueUiUpdate(ent.Owner);
    }

    private void OnRemoveMessage(Entity<CFWorkbenchComponent> ent, ref CFWorkbenchRemoveMessage args)
    {
        if (args.Actor is not { Valid: true } user)
            return;

        var target = GetEntity(args.TargetEntity);
        if (!target.Valid)
            return;

        var containerId = args.FromRecipes ? ent.Comp.RecipesContainerId : ent.Comp.StorageContainerId;
        if (!Container.TryGetContainer(ent.Owner, containerId, out var container))
            return;

        if (!container.Contains(target))
            return;

        if (args.FromRecipes &&
            TryComp(target, out CFBlueprintComponent? blueprint) &&
            blueprint.LockedInWorkbench)
        {
            _popup.PopupEntity(Loc.GetString("cf-workbench-cant-remove-builtin"), ent.Owner, user, PopupType.SmallCaution);
            return;
        }

        Container.Remove(target, container);

        if (!_hands.TryPickupAnyHand(user, target, animateUser: true))
        {
            _transform.SetCoordinates(target, Transform(ent.Owner).Coordinates);
        }

        QueueUiUpdate(ent.Owner);
    }

    private void OnInteractUsing(Entity<CFWorkbenchComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        var intoRecipes = HasComp<CFBlueprintComponent>(args.Used);
        Entity<HandsComponent?>? hands = null;
        if (TryComp<HandsComponent>(args.User, out var handsComp))
            hands = (args.User, handsComp);

        if (!TryInsertItem(ent, args.User, args.Used, intoRecipes, hands))
            return;

        args.Handled = true;
        QueueUiUpdate(ent.Owner);
    }

    private void QueueUiUpdate(EntityUid workbench)
    {
        _queuedUiUpdates.Add(workbench);
    }

    private bool TryInsertItem(
        Entity<CFWorkbenchComponent> ent,
        EntityUid user,
        EntityUid item,
        bool intoRecipes,
        Entity<HandsComponent?>? hands = null)
    {
        var containerId = intoRecipes ? ent.Comp.RecipesContainerId : ent.Comp.StorageContainerId;
        if (!Container.TryGetContainer(ent.Owner, containerId, out var targetContainer))
            return false;

        if (intoRecipes)
        {
            if (ent.Comp.RecipeWhitelist != null && !_whitelist.IsValid(ent.Comp.RecipeWhitelist, item))
            {
                _popup.PopupEntity(Loc.GetString("cf-workbench-cant-insert-recipe"), ent.Owner, user, PopupType.SmallCaution);
                return false;
            }

            TryComp<CFBlueprintComponent>(item, out var blueprint);

            if (ent.Comp.RecipeWhitelist == null && blueprint == null)
            {
                _popup.PopupEntity(Loc.GetString("cf-workbench-cant-insert-recipe"), ent.Owner, user, PopupType.SmallCaution);
                return false;
            }

            if (blueprint != null)
            {
                foreach (var existing in targetContainer.ContainedEntities)
                {
                    if (!TryComp<CFBlueprintComponent>(existing, out var existingBp))
                        continue;

                    if (existingBp.Blueprint == blueprint.Blueprint)
                    {
                        _popup.PopupEntity(Loc.GetString("cf-workbench-duplicate-recipe"), ent.Owner, user, PopupType.SmallCaution);
                        return false;
                    }
                }

                if (Proto.TryIndex(blueprint.Blueprint, out var targetRecipe) &&
                    targetRecipe.RequiredWorkbench != null &&
                    TryComp(ent.Owner, out MetaDataComponent? meta) &&
                    meta.EntityPrototype?.ID != targetRecipe.RequiredWorkbench.Value.Id)
                {
                    _popup.PopupEntity(Loc.GetString("cf-workbench-wrong-recipe"), ent.Owner, user, PopupType.SmallCaution);
                    return false;
                }
            }
            else
            {
                var protoId = GetEntityProtoId(item);
                if (protoId != string.Empty)
                {
                    foreach (var existing in targetContainer.ContainedEntities)
                    {
                        if (GetEntityProtoId(existing) == protoId)
                        {
                            _popup.PopupEntity(Loc.GetString("cf-workbench-duplicate-recipe"), ent.Owner, user, PopupType.SmallCaution);
                            return false;
                        }
                    }
                }
            }
        }
        else if (ent.Comp.StorageWhitelist != null && !_whitelist.IsValid(ent.Comp.StorageWhitelist, item))
        {
            _popup.PopupEntity(Loc.GetString("cf-workbench-storage-denied"), ent.Owner, user, PopupType.SmallCaution);
            return false;
        }

        if (hands != null && _hands.IsHolding(hands.Value, item))
        {
            if (!_hands.TryDropIntoContainer(hands.Value, item, targetContainer))
                return false;
        }
        else
        {
            if (!Container.CanInsert(item, targetContainer))
                return false;

            Container.Insert(item, targetContainer);
        }

        MergeStackIntoContainer(targetContainer, item);
        return true;
    }

    private void OnCraftFinished(Entity<CFWorkbenchComponent> ent, ref CFCraftDoAfterEvent args)
    {
        ent.Comp.ActiveUser = null;
        Dirty(ent);

        if (args.Cancelled || args.Handled)
        {
            QueueUiUpdate(ent.Owner);
            return;
        }

        if (!Proto.TryIndex(args.RecipeId, out var recipe))
            return;

        if (!CanCraft(ent, recipe, args.User, out var availableEntities))
        {
            _popup.PopupEntity(Loc.GetString("cf-workbench-cant-craft"), ent.Owner, args.User);
            return;
        }

        ExecuteCraft(ent, args.User, recipe, availableEntities);
        args.Handled = true;
    }

    private void OnDisassembleFinished(Entity<CFWorkbenchComponent> ent, ref CFDisassembleDoAfterEvent args)
    {
        ent.Comp.ActiveUser = null;
        Dirty(ent);

        if (args.Cancelled || args.Handled)
        {
            QueueUiUpdate(ent.Owner);
            return;
        }

        if (!Proto.TryIndex(args.RecipeId, out var recipe))
            return;

        var targetEntity = GetEntity(args.TargetEntity);
        if (!targetEntity.Valid)
            return;

        ExecuteDisassemble(ent, recipe, targetEntity, args.User);
        args.Handled = true;
    }

    #region Crafting Logic

    private bool CanCraft(
        Entity<CFWorkbenchComponent> workbench,
        CFCraftingPrototype recipe,
        EntityUid user,
        out HashSet<EntityUid> availableEntities)
    {
        availableEntities = new HashSet<EntityUid>();

        if (!CheckWorkbenchAccess(recipe, workbench.Owner))
            return false;

        if (!Container.TryGetContainer(workbench.Owner, workbench.Comp.RecipesContainerId, out var recipeBook))
            return false;

        if (!CheckRecipeBookAccess(recipe, recipeBook))
            return false;

        if (!HasBlueprintUses(recipe, recipeBook))
            return false;

        if (!CheckUserAccess(recipe, user))
            return false;

        availableEntities = GetAvailableEntities(workbench.Owner, workbench.Comp);
        if (!CheckRequirements(recipe, availableEntities))
            return false;

        return true;
    }

    private bool HasBlueprintUses(CFCraftingPrototype recipe, BaseContainer recipeBook)
    {
        if (!TryGetRecipeBlueprint(recipe, recipeBook, out _, out var blueprint))
            return true;

        if (blueprint.InfiniteUses)
            return true;

        var maxUses = Math.Max(blueprint.MaxUses, 0);
        var remaining = blueprint.UsesRemaining < 0
            ? maxUses
            : Math.Clamp(blueprint.UsesRemaining, 0, maxUses);

        return remaining > 0;
    }

    private bool TryGetRecipeBlueprint(
        CFCraftingPrototype recipe,
        BaseContainer recipeBook,
        out EntityUid blueprintEntity,
        out CFBlueprintComponent blueprint)
    {
        blueprintEntity = default;
        blueprint = null!;

        if (recipe.RecipeItem != null)
        {
            foreach (var entity in recipeBook.ContainedEntities)
            {
                if (TryComp(entity, out MetaDataComponent? meta) &&
                    meta.EntityPrototype?.ID == recipe.RecipeItem.Value.Id &&
                    TryComp(entity, out CFBlueprintComponent? bp) &&
                    bp.Blueprint.Id == recipe.ID)
                {
                    blueprintEntity = entity;
                    blueprint = bp;
                    return true;
                }
            }
        }
        else if (recipe.RecipeWhitelist != null)
        {
            foreach (var entity in recipeBook.ContainedEntities)
            {
                if (!TryComp(entity, out CFBlueprintComponent? bp))
                    continue;

                if (bp.Blueprint.Id != recipe.ID)
                    continue;

                if (!_whitelist.IsValid(recipe.RecipeWhitelist, entity))
                    continue;

                blueprintEntity = entity;
                blueprint = bp;
                return true;
            }
        }

        return false;
    }

    private bool CheckUserAccess(CFCraftingPrototype recipe, EntityUid user)
    {
        return GetUserAccessBlockers(recipe, user) == CFRecipeAccessBlockers.None;
    }

    private CFRecipeAccessBlockers GetUserAccessBlockers(CFCraftingPrototype recipe, EntityUid user)
    {
        var blockers = CFRecipeAccessBlockers.None;

        if (_mobState.IsIncapacitated(user))
            blockers |= CFRecipeAccessBlockers.Incapacitated;

        var hasDepartmentRestriction = recipe.AvailableFaction.Count > 0;
        var hasJobRestriction = recipe.AvailableJobs.Count > 0;

        if (!hasDepartmentRestriction && !hasJobRestriction)
            return blockers;

        if (!TryComp<MindContainerComponent>(user, out var mindContainer) ||
            !mindContainer.Mind.HasValue)
        {
            blockers |= CFRecipeAccessBlockers.MissingMind;

            if (hasDepartmentRestriction)
                blockers |= CFRecipeAccessBlockers.Department;

            if (hasJobRestriction)
                blockers |= CFRecipeAccessBlockers.Job;

            return blockers;
        }

        if (hasDepartmentRestriction)
        {
            if (!_jobs.MindTryGetJob(mindContainer.Mind.Value, out var jobProto) ||
                !_jobs.TryGetDepartment(jobProto.ID, out var department) ||
                !recipe.AvailableFaction.Contains(department.ID))
            {
                blockers |= CFRecipeAccessBlockers.Department;
            }
        }

        if (hasJobRestriction)
        {
            var hasValidJob = false;
            foreach (var jobId in recipe.AvailableJobs)
            {
                if (_jobs.MindHasJobWithId(mindContainer.Mind.Value, jobId.Id))
                {
                    hasValidJob = true;
                    break;
                }
            }

            if (!hasValidJob)
                blockers |= CFRecipeAccessBlockers.Job;
        }

        return blockers;
    }

    private void StartCraft(Entity<CFWorkbenchComponent> workbench, EntityUid user, CFCraftingPrototype recipe)
    {
        var craftSpeed = MathF.Max(workbench.Comp.CraftSpeed, 0.01f);
        var intMultiplier = GetIntelligenceMultiplier(user);
        var craftTime = (int)Math.Ceiling(recipe.CraftTime / (craftSpeed * intMultiplier));

        var doAfterArgs = new DoAfterArgs(
            EntityManager,
            user,
            TimeSpan.FromSeconds(craftTime),
            new CFCraftDoAfterEvent(recipe.ID),
            workbench.Owner,
            workbench.Owner)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
            BlockDuplicate = true
        };

        if (_doAfter.TryStartDoAfter(doAfterArgs))
        {
            workbench.Comp.ActiveUser = user;
            Dirty(workbench);
            QueueUiUpdate(workbench.Owner);

            ProcessConditions(workbench, user, recipe, CFCraftConditionPhases.Start, postCraft: false);

            var sound = recipe.CraftSound ?? workbench.Comp.CraftSound;
            if (sound != null)
                _audio.PlayPvs(sound, workbench.Owner);
        }
    }

    private void ProcessConditions(
        Entity<CFWorkbenchComponent> workbench,
        EntityUid user,
        CFCraftingPrototype recipe,
        CFCraftConditionPhases phase,
        bool postCraft)
    {
        foreach (var condition in recipe.Conditions)
        {
            if ((condition.Phases & phase) != 0 &&
                !condition.CheckCondition(EntityManager, Proto, workbench.Owner, user))
            {
                condition.FailedEffect(EntityManager, Proto, workbench.Owner, user);
            }

            if (postCraft)
                condition.PostCraft(EntityManager, Proto, workbench.Owner, user);
        }
    }

    private void ExecuteCraft(
        Entity<CFWorkbenchComponent> workbench,
        EntityUid user,
        CFCraftingPrototype recipe,
        HashSet<EntityUid> availableEntities)
    {
        ProcessConditions(workbench, user, recipe, CFCraftConditionPhases.Finish, postCraft: true);

        foreach (var req in recipe.Requirements)
        {
            req.PostCraft(EntityManager, Proto, availableEntities);
        }

        if (!Container.TryGetContainer(workbench.Owner, workbench.Comp.StorageContainerId, out var storage))
            return;

        for (var i = 0; i < recipe.ResultCount; i++)
        {
            var resultEntity = Spawn(recipe.Result);
            var crafted = EnsureComp<CFCraftedFromRecipeComponent>(resultEntity);
            crafted.RecipeId = recipe.ID;

            var offset = new Vector2(
                _random.NextFloat(-0.25f, 0.25f),
                _random.NextFloat(-0.25f, 0.25f));

            if (Container.CanInsert(resultEntity, storage))
            {
                Container.Insert(resultEntity, storage);
                MergeStackIntoContainer(storage, resultEntity);
            }
            else
            {
                _transform.SetCoordinates(resultEntity,
                    Transform(workbench.Owner).Coordinates.Offset(offset));
            }
        }

        ConsumeBlueprintUse(workbench, recipe);
        UpdateUIState(workbench, user);
    }

    private void ConsumeBlueprintUse(Entity<CFWorkbenchComponent> workbench, CFCraftingPrototype recipe)
    {
        if (!Container.TryGetContainer(workbench.Owner, workbench.Comp.RecipesContainerId, out var recipeBook))
            return;

        if (!TryGetRecipeBlueprint(recipe, recipeBook, out var blueprintEntity, out var blueprint))
            return;

        if (blueprint.InfiniteUses)
            return;

        var maxUses = Math.Max(blueprint.MaxUses, 0);
        if (maxUses == 0)
        {
            blueprint.UsesRemaining = 0;
            Dirty(blueprintEntity, blueprint);
            return;
        }

        var remaining = blueprint.UsesRemaining < 0
            ? maxUses
            : Math.Clamp(blueprint.UsesRemaining, 0, maxUses);

        if (remaining <= 0)
            return;

        blueprint.UsesRemaining = remaining - 1;
        Dirty(blueprintEntity, blueprint);
    }

    private void MergeStackIntoContainer(BaseContainer container, EntityUid item)
    {
        if (!TryComp(item, out StackComponent? newStack))
            return;

        var hasNewRecipe = TryComp(item, out CFCraftedFromRecipeComponent? newRecipe);

        foreach (var existing in container.ContainedEntities)
        {
            if (existing == item)
                continue;

            if (!TryComp(existing, out StackComponent? otherStack))
                continue;

            if (otherStack.StackTypeId != newStack.StackTypeId)
                continue;

            var hasExistingRecipe = TryComp(existing, out CFCraftedFromRecipeComponent? existingRecipe);
            if (hasNewRecipe || hasExistingRecipe)
            {
                if (!hasNewRecipe || !hasExistingRecipe)
                    continue;

                if (newRecipe!.RecipeId != existingRecipe!.RecipeId)
                    continue;
            }

            var space = _stack.GetAvailableSpace(otherStack);
            if (space <= 0)
                continue;

            var transfer = Math.Min(newStack.Count, space);
            _stack.SetCount(existing, otherStack.Count + transfer, otherStack);
            _stack.SetCount(item, newStack.Count - transfer, newStack);

            if (newStack.Count <= 0)
            {
                QueueDel(item);
                return;
            }
        }
    }

    private bool TryGetValidDisassembleTarget(
        Entity<CFWorkbenchComponent> workbench,
        CFCraftingPrototype recipe,
        EntityUid target,
        EntityUid user,
        out BaseContainer storage)
    {
        storage = null!;

        if (recipe.DisassembleChance <= 0)
            return false;

        if (!Container.TryGetContainer(workbench.Owner, workbench.Comp.StorageContainerId, out var storageContainer))
            return false;

        if (!storageContainer.Contains(target))
            return false;

        if (!CheckWorkbenchAccess(recipe, workbench.Owner))
            return false;

        if (!Container.TryGetContainer(workbench.Owner, workbench.Comp.RecipesContainerId, out var recipeBook))
            return false;

        if (!CheckRecipeBookAccess(recipe, recipeBook))
            return false;

        if (!CheckUserAccess(recipe, user))
            return false;

        if (TryComp(target, out CFCraftedFromRecipeComponent? crafted))
        {
            if (crafted.RecipeId != recipe.ID)
                return false;

            if (GetEntityProtoId(target) != recipe.Result.Id)
                return false;
        }
        else
        {
            if (GetEntityProtoId(target) != recipe.Result.Id)
                return false;

            if (_sortedRecipes.Count == 0)
                RebuildSortedRecipeList();

            var matches = 0;
            foreach (var proto in _sortedRecipes)
            {
                if (proto.DisassembleChance <= 0)
                    continue;

                if (proto.Result.Id != recipe.Result.Id)
                    continue;

                if (!CheckWorkbenchAccess(proto, workbench.Owner))
                    continue;

                if (!CheckRecipeBookAccess(proto, recipeBook))
                    continue;

                if (!CheckUserAccess(proto, user))
                    continue;

                matches++;
                if (matches > 1)
                    break;
            }

            if (matches != 1)
                return false;
        }

        storage = storageContainer;
        return true;
    }

    private void StartDisassemble(
        Entity<CFWorkbenchComponent> workbench,
        EntityUid user,
        CFCraftingPrototype recipe,
        EntityUid target)
    {
        if (!TryGetValidDisassembleTarget(workbench, recipe, target, user, out _))
            return;

        var craftSpeed = MathF.Max(workbench.Comp.CraftSpeed, 0.01f);
        var intMultiplier = GetIntelligenceMultiplier(user);
        var disassembleTime = (int)Math.Ceiling(recipe.CraftTime / (craftSpeed * intMultiplier));

        var doAfterArgs = new DoAfterArgs(
            EntityManager,
            user,
            TimeSpan.FromSeconds(disassembleTime),
            new CFDisassembleDoAfterEvent(recipe.ID, GetNetEntity(target)),
            workbench.Owner,
            target)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
            BlockDuplicate = true
        };

        if (_doAfter.TryStartDoAfter(doAfterArgs))
        {
            workbench.Comp.ActiveUser = user;
            Dirty(workbench);
            QueueUiUpdate(workbench.Owner);
        }
    }

    private void ExecuteDisassemble(
        Entity<CFWorkbenchComponent> workbench,
        CFCraftingPrototype recipe,
        EntityUid target,
        EntityUid user)
    {
        if (!TryGetValidDisassembleTarget(workbench, recipe, target, user, out var storage))
            return;

        if (!Container.Remove(target, storage))
            return;

        QueueDel(target);

        foreach (var req in recipe.Requirements)
        {
            if (req is CFProtoIdResource protoReq)
            {
                for (var i = 0; i < protoReq.Count; i++)
                {
                    if (_random.NextFloat() > recipe.DisassembleChance)
                        continue;

                    var spawnedEntity = Spawn(protoReq.ProtoId);

                    if (Container.CanInsert(spawnedEntity, storage))
                    {
                        Container.Insert(spawnedEntity, storage);
                        MergeStackIntoContainer(storage, spawnedEntity);
                    }
                    else
                    {
                        var offset = new Vector2(
                            _random.NextFloat(-0.25f, 0.25f),
                            _random.NextFloat(-0.25f, 0.25f));
                        _transform.SetCoordinates(spawnedEntity,
                            Transform(workbench.Owner).Coordinates.Offset(offset));
                    }
                }

                continue;
            }

            if (req is CFStackResource stackReq)
            {
                if (!Proto.TryIndex(stackReq.Stack, out var stackProto))
                    continue;

                var returned = 0;
                for (var i = 0; i < stackReq.Count; i++)
                {
                    if (_random.NextFloat() <= recipe.DisassembleChance)
                        returned++;
                }

                while (returned > 0)
                {
                    var spawnedEntity = Spawn(stackProto.Spawn);

                    if (TryComp(spawnedEntity, out StackComponent? spawnedStack))
                    {
                        var maxCount = _stack.GetMaxCount(spawnedStack);
                        var chunk = Math.Min(returned, maxCount);
                        _stack.SetCount(spawnedEntity, chunk, spawnedStack);
                        returned -= chunk;
                    }
                    else
                    {
                        returned--;
                    }

                    if (Container.CanInsert(spawnedEntity, storage))
                    {
                        Container.Insert(spawnedEntity, storage);
                        MergeStackIntoContainer(storage, spawnedEntity);
                    }
                    else
                    {
                        var offset = new Vector2(
                            _random.NextFloat(-0.25f, 0.25f),
                            _random.NextFloat(-0.25f, 0.25f));
                        _transform.SetCoordinates(spawnedEntity,
                            Transform(workbench.Owner).Coordinates.Offset(offset));
                    }
                }

            }
        }

        UpdateUIState(workbench, user);
    }

    #endregion

    #region UI State

    private void UpdateUIState(Entity<CFWorkbenchComponent> workbench, EntityUid? user = null)
    {
        _queuedUiUpdates.Remove(workbench.Owner);

        if (!Container.TryGetContainer(workbench.Owner, workbench.Comp.StorageContainerId, out var storage))
            return;

        if (!Container.TryGetContainer(workbench.Owner, workbench.Comp.RecipesContainerId, out var recipeBook))
            return;

        if (_sortedRecipes.Count == 0)
            RebuildSortedRecipeList();

        var availableEntities = GetAvailableEntities(workbench.Owner, workbench.Comp);
        var craftableRecipes = new List<CFWorkbenchRecipeEntry>();
        var lockedRecipes = new List<CFWorkbenchRecipeEntry>();
        var disassembleItems = new List<CFWorkbenchDisassembleEntry>();
        var storageItems = new List<CFWorkbenchStoredEntry>();
        var recipeItems = new List<CFWorkbenchStoredEntry>();
        var blueprintUsesRemainingByRecipeId = new Dictionary<string, int>();

        foreach (var entity in storage.ContainedEntities)
        {
            var stackCount = TryComp(entity, out StackComponent? stack) ? stack.Count : 0;
            storageItems.Add(new CFWorkbenchStoredEntry(
                GetNetEntity(entity),
                Name(entity),
                GetEntityProtoId(entity),
                stackCount,
                string.Empty,
                0,
                0,
                canRemove: true));
        }

        foreach (var entity in recipeBook.ContainedEntities)
        {
            var stackCount = TryComp(entity, out StackComponent? stack) ? stack.Count : 0;

            var blueprintRecipeId = string.Empty;
            var blueprintUsesRemaining = 0;
            var blueprintMaxUses = 0;
            var canRemove = true;

            if (TryComp(entity, out CFBlueprintComponent? blueprint))
            {
                blueprintRecipeId = blueprint.Blueprint.Id;
                canRemove = !blueprint.LockedInWorkbench;

                if (blueprint.InfiniteUses)
                {
                    blueprintUsesRemaining = -1;
                    blueprintMaxUses = -1;
                }
                else
                {
                    blueprintMaxUses = Math.Max(blueprint.MaxUses, 0);
                    blueprintUsesRemaining = blueprint.UsesRemaining < 0
                        ? blueprintMaxUses
                        : Math.Clamp(blueprint.UsesRemaining, 0, blueprintMaxUses);
                }

                if (blueprintRecipeId != string.Empty)
                    blueprintUsesRemainingByRecipeId[blueprintRecipeId] = blueprintUsesRemaining;
            }

            recipeItems.Add(new CFWorkbenchStoredEntry(
                GetNetEntity(entity),
                Name(entity),
                GetEntityProtoId(entity),
                stackCount,
                blueprintRecipeId,
                blueprintUsesRemaining,
                blueprintMaxUses,
                canRemove));
        }

        var disassembleRecipesByResult = new Dictionary<string, List<CFCraftingPrototype>>();
        var disassembleRecipeIds = new HashSet<string>();
        var selectedRecipeRequirementProgress = new List<CFRequirementProgress>();
        var selectedRecipeAccessBlockers = CFRecipeAccessBlockers.None;

        foreach (var proto in _sortedRecipes)
        {
            if (!CheckWorkbenchAccess(proto, workbench.Owner))
                continue;

            if (!CheckRecipeBookAccess(proto, recipeBook))
                continue;

            var accessOk = true;

            if (user != null)
            {
                var blockers = GetUserAccessBlockers(proto, user.Value);
                accessOk = blockers == CFRecipeAccessBlockers.None;

                if (workbench.Comp.SelectedRecipe == proto.ID)
                    selectedRecipeAccessBlockers = blockers;
            }
            else
            {
                if (proto.AvailableFaction.Count > 0 || proto.AvailableJobs.Count > 0)
                    continue;
            }

            if (workbench.Comp.SelectedRecipe == proto.ID)
                selectedRecipeRequirementProgress = GetRequirementProgress(proto, availableEntities);

            var hasBlueprintUses =
                (proto.RecipeItem == null && proto.RecipeWhitelist == null) ||
                !blueprintUsesRemainingByRecipeId.TryGetValue(proto.ID, out var remainingUses) ||
                remainingUses != 0;

            var craftable = accessOk && hasBlueprintUses && CheckRequirements(proto, availableEntities);

            var entry = new CFWorkbenchRecipeEntry(proto.ID, craftable);

            if (craftable)
                craftableRecipes.Add(entry);
            else
                lockedRecipes.Add(entry);

            if (accessOk && proto.DisassembleChance > 0)
            {
                disassembleRecipeIds.Add(proto.ID);

                if (!disassembleRecipesByResult.TryGetValue(proto.Result.Id, out var list))
                {
                    list = new List<CFCraftingPrototype>();
                    disassembleRecipesByResult[proto.Result.Id] = list;
                }

                list.Add(proto);
            }
        }

        foreach (var entity in storage.ContainedEntities)
        {
            CFCraftingPrototype? recipe = null;

            if (TryComp(entity, out CFCraftedFromRecipeComponent? crafted) &&
                disassembleRecipeIds.Contains(crafted.RecipeId.Id) &&
                Proto.TryIndex(crafted.RecipeId, out var craftedRecipe) &&
                craftedRecipe.DisassembleChance > 0 &&
                GetEntityProtoId(entity) == craftedRecipe.Result.Id)
            {
                recipe = craftedRecipe;
            }
            else
            {
                var resultId = GetEntityProtoId(entity);
                if (resultId != string.Empty &&
                    disassembleRecipesByResult.TryGetValue(resultId, out var candidates) &&
                    candidates.Count == 1)
                {
                    recipe = candidates[0];
                }
            }

            if (recipe == null)
                continue;

            disassembleItems.Add(new CFWorkbenchDisassembleEntry(GetNetEntity(entity), recipe.ID, Name(entity)));
        }

        var recipes = new List<CFWorkbenchRecipeEntry>(craftableRecipes.Count + lockedRecipes.Count);
        recipes.AddRange(craftableRecipes);
        recipes.AddRange(lockedRecipes);

        var state = new CFWorkbenchUiState(
            recipes,
            disassembleItems,
            storageItems,
            recipeItems,
            GetNetEntity(workbench.Owner),
            workbench.Comp.SelectedRecipe,
            selectedRecipeRequirementProgress,
            selectedRecipeAccessBlockers,
            workbench.Comp.ActiveUser != null);

        _ui.SetUiState(workbench.Owner, CFWorkbenchUiKey.Key, state);
    }

    #endregion

    #region Intelligence Modifier

    /// <summary>
    /// Gets crafting speed multiplier based on user's Intelligence stat.
    /// </summary>
    private float GetIntelligenceMultiplier(EntityUid user)
    {
        if (TryComp<CFSpecialComponent>(user, out var special))
        {
            var intelligence = special.Stats.GetValueOrDefault(CFSpecialStatType.Intelligence, 5);
            return CFIntelligenceModifierSystem.GetCraftingSpeedMultiplier(intelligence);
        }
        return 1.0f;
    }

    #endregion
}
