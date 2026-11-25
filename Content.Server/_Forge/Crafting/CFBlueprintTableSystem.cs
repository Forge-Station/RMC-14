using System.Diagnostics.CodeAnalysis;
using System.Linq;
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
using Content.Shared.DoAfter;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Popups;
using Content.Shared.Stacks;
using Content.Shared.UserInterface;
using Content.Shared.Interaction;
using Content.Shared.Mobs.Systems;
using Content.Shared.Whitelist;
using Robust.Server.Audio;
using Robust.Server.GameObjects;
using Robust.Shared.Containers;
using Robust.Shared.Random;

namespace Content.Server._Forge.Crafting;

/// <summary>
/// Server system for blueprint table operations (restore/copy/study/repair).
/// </summary>
public sealed class CFBlueprintTableSystem : CFSharedCraftingSystem
{
    [Dependency] private readonly AudioSystem _audio = null!;
    [Dependency] private readonly DoAfterSystem _doAfter = null!;
    [Dependency] private readonly PopupSystem _popup = null!;
    [Dependency] private readonly UserInterfaceSystem _ui = null!;
    [Dependency] private readonly SharedTransformSystem _transform = null!;
    [Dependency] private readonly IRobustRandom _random = null!;
    [Dependency] private readonly SharedHandsSystem _hands = null!;
    [Dependency] private readonly EntityWhitelistSystem _whitelist = null!;
    [Dependency] private readonly MobStateSystem _mobState = null!;
    [Dependency] private readonly SharedStackSystem _stack = null!;

    private readonly HashSet<EntityUid> _queuedUiUpdates = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CFBlueprintTableComponent, EntInsertedIntoContainerMessage>(OnContainerChanged);
        SubscribeLocalEvent<CFBlueprintTableComponent, EntRemovedFromContainerMessage>(OnContainerChanged);

        SubscribeLocalEvent<CFBlueprintTableComponent, BeforeActivatableUIOpenEvent>(OnBeforeUIOpen);
        Subs.BuiEvents<CFBlueprintTableComponent>(CFBlueprintTableUiKey.Key,
            subs =>
            {
                subs.Event<CFBlueprintTableSelectOperationMessage>(OnSelectOperation);
                subs.Event<CFBlueprintTableExecuteOperationMessage>(OnExecuteOperation);
                subs.Event<CFBlueprintTableInsertMessage>(OnInsertMessage);
                subs.Event<CFBlueprintTableRemoveMessage>(OnRemoveMessage);
            });

        SubscribeLocalEvent<CFBlueprintTableComponent, CFBlueprintTableDoAfterEvent>(OnOperationFinished);
        SubscribeLocalEvent<CFBlueprintTableComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<CFBlueprintTableComponent, InteractUsingEvent>(OnInteractUsing);
    }

    private void OnMapInit(Entity<CFBlueprintTableComponent> ent, ref MapInitEvent args)
    {
        Container.EnsureContainer<ContainerSlot>(ent.Owner, ent.Comp.SlotContainerId);
        Container.EnsureContainer<Container>(ent.Owner, ent.Comp.StorageContainerId);
    }

    private void OnInteractUsing(Entity<CFBlueprintTableComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        var user = args.User;
        var used = args.Used;

        var intoSlot = HasComp<CFBlueprintComponent>(used) || HasComp<CFBlueprintStudySourceComponent>(used);

        Entity<HandsComponent?>? hands = null;
        if (TryComp<HandsComponent>(user, out var handsComp))
            hands = (user, handsComp);

        if (!TryInsertItem(ent, user, used, intoSlot, hands))
            return;

        args.Handled = true;
    }

    private bool TryInsertItem(
        Entity<CFBlueprintTableComponent> table,
        EntityUid user,
        EntityUid item,
        bool intoSlot,
        Entity<HandsComponent?>? hands)
    {
        var containerId = intoSlot ? table.Comp.SlotContainerId : table.Comp.StorageContainerId;
        if (!Container.TryGetContainer(table.Owner, containerId, out var container))
            return false;

        if (intoSlot)
        {
            if (!HasComp<CFBlueprintComponent>(item) && !HasComp<CFBlueprintStudySourceComponent>(item))
            {
                _popup.PopupEntity(Loc.GetString("cf-blueprint-table-popup-invalid-slot-item"), table.Owner, user, PopupType.SmallCaution);
                return false;
            }

            if (container.ContainedEntities.Count > 0)
            {
                _popup.PopupEntity(Loc.GetString("cf-blueprint-table-popup-slot-occupied"), table.Owner, user, PopupType.SmallCaution);
                return false;
            }
        }
        else
        {
            if (table.Comp.StorageWhitelist != null && !_whitelist.IsValid(table.Comp.StorageWhitelist, item))
            {
                _popup.PopupEntity(Loc.GetString("cf-workbench-storage-denied"), table.Owner, user, PopupType.SmallCaution);
                return false;
            }
        }

        if (hands != null)
        {
            if (!_hands.TryDropIntoContainer(hands.Value, item, container))
                return false;
        }
        else
        {
            if (!Container.Insert(item, container))
                return false;
        }

        if (!intoSlot)
            MergeStackIntoContainer(container, item);

        _popup.PopupEntity(
            Loc.GetString(intoSlot
                ? "cf-blueprint-table-popup-inserted-slot"
                : "cf-blueprint-table-popup-inserted-storage"),
            table.Owner,
            user);
        QueueUiUpdate(table.Owner);
        return true;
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
            if (!TryComp(uid, out CFBlueprintTableComponent? comp))
                continue;

            UpdateUiState((uid, comp));
        }
    }

    private void OnContainerChanged<T>(Entity<CFBlueprintTableComponent> ent, ref T args)
    {
        QueueUiUpdate(ent.Owner);
    }

    private void QueueUiUpdate(EntityUid table)
    {
        _queuedUiUpdates.Add(table);
    }

    private void OnBeforeUIOpen(Entity<CFBlueprintTableComponent> ent, ref BeforeActivatableUIOpenEvent args)
    {
        UpdateUiState(ent);
    }

    private void OnSelectOperation(Entity<CFBlueprintTableComponent> ent, ref CFBlueprintTableSelectOperationMessage args)
    {
        if (ent.Comp.SelectedOperation != args.Operation)
        {
            ent.Comp.SelectedOperation = args.Operation;
            UpdateUiState(ent);
        }
    }

    private void OnExecuteOperation(Entity<CFBlueprintTableComponent> ent, ref CFBlueprintTableExecuteOperationMessage args)
    {
        if (args.Actor is not { Valid: true } user)
            return;

        if (_mobState.IsIncapacitated(user))
        {
            _popup.PopupEntity(Loc.GetString("cf-access-warning-incapacitated"), ent.Owner, user, PopupType.MediumCaution);
            return;
        }

        if (!CanExecuteOperation(ent, args.Operation, out _))
        {
            _popup.PopupEntity(Loc.GetString("cf-blueprint-table-popup-blocked-generic"), ent.Owner, user, PopupType.MediumCaution);
            return;
        }

        StartOperation(ent, user, args.Operation);
    }

    private void StartOperation(Entity<CFBlueprintTableComponent> table, EntityUid user, CFBlueprintTableOperation operation)
    {
        if (!TryGetOperationPrototype(table.Comp, operation, out var opProto))
            return;

        var craftSpeed = MathF.Max(table.Comp.CraftSpeed, 0.01f);
        var intMultiplier = GetIntelligenceMultiplier(user);
        var craftTime = (int)Math.Ceiling(opProto.Time / (craftSpeed * intMultiplier));

        var doAfterArgs = new DoAfterArgs(
            EntityManager,
            user,
            TimeSpan.FromSeconds(craftTime),
            new CFBlueprintTableDoAfterEvent(operation),
            table.Owner,
            table.Owner)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
            BlockDuplicate = true
        };

        if (_doAfter.TryStartDoAfter(doAfterArgs))
        {
            table.Comp.ActiveUser = user;
            Dirty(table);
            QueueUiUpdate(table.Owner);

            var sound = opProto.Sound ?? table.Comp.OperationSound;
            if (sound != null)
                _audio.PlayPvs(sound, table.Owner);

            _popup.PopupEntity(Loc.GetString("cf-blueprint-table-popup-start"), table.Owner, user);
        }
    }

    private void OnOperationFinished(Entity<CFBlueprintTableComponent> ent, ref CFBlueprintTableDoAfterEvent args)
    {
        ent.Comp.ActiveUser = null;
        Dirty(ent);

        if (args.Cancelled || args.Handled)
        {
            QueueUiUpdate(ent.Owner);
            return;
        }

        if (!CanExecuteOperation(ent, args.Operation, out var availableEntities))
        {
            _popup.PopupEntity(Loc.GetString("cf-blueprint-table-popup-blocked-generic"), ent.Owner, args.User, PopupType.MediumCaution);
            QueueUiUpdate(ent.Owner);
            return;
        }

        ExecuteOperation(ent, args.User, args.Operation, availableEntities);
        args.Handled = true;
    }

    private void ExecuteOperation(
        Entity<CFBlueprintTableComponent> table,
        EntityUid user,
        CFBlueprintTableOperation operation,
        HashSet<EntityUid> availableEntities)
    {
        var requirements = GetRequirementsForOperation(table.Comp, operation);

        foreach (var req in requirements)
        {
            req.PostCraft(EntityManager, Proto, availableEntities);
        }

        if (!Container.TryGetContainer(table.Owner, table.Comp.SlotContainerId, out var slot))
            return;

        if (slot.ContainedEntities.Count == 0)
            return;

        var slotItem = slot.ContainedEntities[0];

        switch (operation)
        {
            case CFBlueprintTableOperation.Restore:
                if (TryComp(slotItem, out CFBlueprintComponent? blueprint))
                {
                    var maxUses = GetNormalizedMaxUses(blueprint);
                    var remaining = GetNormalizedRemainingUses(blueprint);

                    blueprint.UsesRemaining = Math.Min(remaining + 1, maxUses);
                    Dirty(slotItem, blueprint);
                    _popup.PopupEntity(Loc.GetString("cf-blueprint-table-popup-success-restore"), table.Owner, user, PopupType.Medium);
                }
                break;

            case CFBlueprintTableOperation.Repair:
                if (TryComp(slotItem, out CFBlueprintComponent? repairBlueprint))
                {
                    var maxUses = GetNormalizedMaxUses(repairBlueprint);
                    repairBlueprint.UsesRemaining = Math.Min(1, maxUses);
                    Dirty(slotItem, repairBlueprint);
                    _popup.PopupEntity(Loc.GetString("cf-blueprint-table-popup-success-repair"), table.Owner, user, PopupType.Medium);
                }
                break;

            case CFBlueprintTableOperation.Copy:
                if (TryComp(slotItem, out CFBlueprintComponent? sourceBlueprint))
                {
                    var maxUses = GetNormalizedMaxUses(sourceBlueprint);
                    var remaining = GetNormalizedRemainingUses(sourceBlueprint);

                    sourceBlueprint.UsesRemaining = Math.Max(0, remaining - 1);
                    Dirty(slotItem, sourceBlueprint);

                    var newGen = Math.Min(3, sourceBlueprint.Generation + 1);
                    var newBlueprint = Spawn(GetEntityProtoId(slotItem));

                    if (TryComp(newBlueprint, out CFBlueprintComponent? targetComp))
                    {
                        targetComp.Generation = newGen;
                        targetComp.InfiniteUses = false;
                        targetComp.LockedInWorkbench = false;
                        targetComp.MaxUses = newGen >= 3 ? 1 : Math.Max(1, maxUses / 2);
                        targetComp.UsesRemaining = targetComp.MaxUses;
                        Dirty(newBlueprint, targetComp);
                    }

                    GiveItemToUserOrDrop(table.Owner, user, newBlueprint);
                    _popup.PopupEntity(Loc.GetString("cf-blueprint-table-popup-success-copy"), table.Owner, user, PopupType.Medium);
                }
                break;

            case CFBlueprintTableOperation.Study:
                if (TryComp(slotItem, out CFBlueprintStudySourceComponent? studySource))
                {
                    if (studySource.StudyBlueprints.Count > 0 && _random.Prob(table.Comp.StudyBaseChance))
                    {
                        var blueprintProto = _random.Pick(studySource.StudyBlueprints);
                        var createdBlueprint = Spawn(blueprintProto);

                        if (!TryComp(createdBlueprint, out CFBlueprintComponent? bpComp))
                        {
                            QueueDel(createdBlueprint);
                            _popup.PopupEntity(Loc.GetString("cf-blueprint-table-popup-invalid-study-config"), table.Owner, user, PopupType.SmallCaution);
                            break;
                        }

                        bpComp.Generation = 1;
                        bpComp.InfiniteUses = false;
                        bpComp.LockedInWorkbench = false;

                        var baseMaxUses = Math.Max(bpComp.MaxUses, 0);
                        bpComp.MaxUses = Math.Max(1, baseMaxUses / 2);
                        bpComp.UsesRemaining = bpComp.MaxUses;
                        Dirty(createdBlueprint, bpComp);

                        GiveItemToUserOrDrop(table.Owner, user, createdBlueprint);
                        _popup.PopupEntity(Loc.GetString("cf-blueprint-table-popup-success-study"), table.Owner, user, PopupType.Medium);
                    }
                    else
                    {
                        _popup.PopupEntity(Loc.GetString("cf-blueprint-table-popup-fail-study"), table.Owner, user, PopupType.MediumCaution);
                    }
                }
                break;
        }

        UpdateUiState(table);
    }

    private void GiveItemToUserOrDrop(EntityUid table, EntityUid user, EntityUid item)
    {
        if (!_hands.TryPickupAnyHand(user, item))
        {
            _transform.SetCoordinates(item, _transform.GetMoverCoordinates(table));
        }
    }

    private bool CanExecuteOperation(
        Entity<CFBlueprintTableComponent> table,
        CFBlueprintTableOperation operation,
        out HashSet<EntityUid> availableEntities)
    {
        availableEntities = new HashSet<EntityUid>();

        if (!Container.TryGetContainer(table.Owner, table.Comp.SlotContainerId, out var slot))
            return false;

        if (slot.ContainedEntities.Count == 0)
            return false;

        var slotItem = slot.ContainedEntities[0];

        availableEntities = GetAvailableEntitiesForTable(table);
        var requirements = GetRequirementsForOperation(table.Comp, operation);

        foreach (var req in requirements)
        {
            if (!req.CheckRequirement(EntityManager, Proto, availableEntities))
                return false;
        }

        switch (operation)
        {
            case CFBlueprintTableOperation.Restore:
                if (!TryComp(slotItem, out CFBlueprintComponent? bpRestore))
                    return false;
                if (bpRestore.InfiniteUses || bpRestore.Generation >= 3)
                    return false;
                var restoreRemaining = GetNormalizedRemainingUses(bpRestore);
                return restoreRemaining > 0 &&
                       restoreRemaining < Math.Max(bpRestore.MaxUses, 0);

            case CFBlueprintTableOperation.Repair:
                if (!TryComp(slotItem, out CFBlueprintComponent? bpRepair))
                    return false;
                if (bpRepair.InfiniteUses || bpRepair.Generation >= 3)
                    return false;
                return GetNormalizedRemainingUses(bpRepair) == 0;

            case CFBlueprintTableOperation.Copy:
                if (!TryComp(slotItem, out CFBlueprintComponent? bpCopy))
                    return false;
                if (bpCopy.InfiniteUses || bpCopy.Generation >= 3)
                    return false;
                return GetNormalizedRemainingUses(bpCopy) > 0;

            case CFBlueprintTableOperation.Study:
                if (!TryComp(slotItem, out CFBlueprintStudySourceComponent? studySource))
                    return false;
                return studySource.StudyBlueprints.Count > 0;
        }

        return false;
    }

    private bool TryGetOperationPrototype(
        CFBlueprintTableComponent comp,
        CFBlueprintTableOperation operation,
        [NotNullWhen(true)] out CFBlueprintOperationPrototype? proto)
    {
        var protoId = operation switch
        {
            CFBlueprintTableOperation.Restore => comp.RestoreOperation,
            CFBlueprintTableOperation.Copy => comp.CopyOperation,
            CFBlueprintTableOperation.Study => comp.StudyOperation,
            CFBlueprintTableOperation.Repair => comp.RepairOperation,
            _ => comp.RestoreOperation
        };

        return Proto.TryIndex(protoId, out proto);
    }

    private List<CFCraftRequirement> GetRequirementsForOperation(
        CFBlueprintTableComponent comp,
        CFBlueprintTableOperation operation)
    {
        return TryGetOperationPrototype(comp, operation, out var proto)
            ? proto.Requirements
            : new List<CFCraftRequirement>();
    }

    private HashSet<EntityUid> GetAvailableEntitiesForTable(Entity<CFBlueprintTableComponent> table)
    {
        var entities = new HashSet<EntityUid>();
        if (Container.TryGetContainer(table.Owner, table.Comp.StorageContainerId, out var storage))
        {
            entities.UnionWith(storage.ContainedEntities);
        }

        return entities;
    }

    private void OnInsertMessage(Entity<CFBlueprintTableComponent> ent, ref CFBlueprintTableInsertMessage args)
    {
        if (args.Actor is not { Valid: true } user)
            return;

        if (!TryComp<HandsComponent>(user, out var hands))
            return;

        var held = _hands.GetActiveItem((user, hands));
        if (held == null)
        {
            _popup.PopupEntity(Loc.GetString("cf-blueprint-table-popup-no-item"), ent.Owner, user, PopupType.SmallCaution);
            return;
        }

        TryInsertItem(ent, user, held.Value, !args.IntoStorage, (user, hands));
    }

    private void OnRemoveMessage(Entity<CFBlueprintTableComponent> ent, ref CFBlueprintTableRemoveMessage args)
    {
        if (args.Actor is not { Valid: true } user)
            return;

        var target = GetEntity(args.TargetEntity);
        if (!target.Valid)
            return;

        var containerId = args.FromStorage ? ent.Comp.StorageContainerId : ent.Comp.SlotContainerId;
        if (!Container.TryGetContainer(ent.Owner, containerId, out var container))
            return;

        if (!container.Contains(target))
            return;

        if (!args.FromStorage && TryComp(target, out CFBlueprintComponent? bp) && bp.LockedInWorkbench)
        {
            _popup.PopupEntity(Loc.GetString("cf-workbench-cant-remove-builtin"), ent.Owner, user, PopupType.SmallCaution);
            return;
        }

        Container.Remove(target, container);

        if (!_hands.TryPickupAnyHand(user, target, animateUser: true))
        {
            _transform.SetCoordinates(target, _transform.GetMoverCoordinates(ent.Owner));
        }

        _popup.PopupEntity(Loc.GetString("cf-blueprint-table-popup-removed"), ent.Owner, user);
        QueueUiUpdate(ent.Owner);
    }

    private void UpdateUiState(Entity<CFBlueprintTableComponent> table)
    {
        _queuedUiUpdates.Remove(table.Owner);

        if (!Container.TryGetContainer(table.Owner, table.Comp.SlotContainerId, out var slot))
            return;

        if (!Container.TryGetContainer(table.Owner, table.Comp.StorageContainerId, out var storage))
            return;

        EntityUid? slotItem = null;
        if (slot.ContainedEntities.Count > 0)
            slotItem = slot.ContainedEntities[0];

        var slotKind = CFBlueprintTableSlotKind.None;
        var blueprintRecipeId = string.Empty;
        var blueprintUsesRemaining = 0;
        var blueprintMaxUses = 0;
        var blueprintGeneration = 0;
        var studyChance = 0f;

        if (slotItem != null)
        {
            if (TryComp(slotItem.Value, out CFBlueprintComponent? bp))
            {
                slotKind = CFBlueprintTableSlotKind.Blueprint;
                blueprintRecipeId = bp.Blueprint.Id;

                if (bp.InfiniteUses)
                {
                    blueprintMaxUses = -1;
                    blueprintUsesRemaining = -1;
                }
                else
                {
                    var maxUses = Math.Max(bp.MaxUses, 0);
                    blueprintMaxUses = maxUses;
                    blueprintUsesRemaining = bp.UsesRemaining < 0
                        ? maxUses
                        : Math.Clamp(bp.UsesRemaining, 0, maxUses);
                }

                blueprintGeneration = bp.Generation;
            }
            else if (HasComp<CFBlueprintStudySourceComponent>(slotItem.Value))
            {
                slotKind = CFBlueprintTableSlotKind.Item;
                studyChance = table.Comp.StudyBaseChance;
            }
        }

        var storageItems = new List<CFWorkbenchStoredEntry>();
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
                true));
        }

        var availableEntities = GetAvailableEntitiesForTable(table);
        var opAvailability = new Dictionary<CFBlueprintTableOperation, bool>();

        foreach (CFBlueprintTableOperation op in Enum.GetValues(typeof(CFBlueprintTableOperation)))
        {
            opAvailability[op] = CanExecuteOperation(table, op, out _);
        }

        var selectedRequirements = GetRequirementProgressForOp(
            table.Comp.SelectedOperation,
            table.Comp,
            availableEntities);

        var state = new CFBlueprintTableUiState(
            GetNetEntity(table.Owner),
            slotItem != null ? GetNetEntity(slotItem.Value) : null,
            slotKind,
            storageItems,
            table.Comp.SelectedOperation,
            selectedRequirements,
            opAvailability,
            table.Comp.ActiveUser != null,
            blueprintRecipeId,
            blueprintUsesRemaining,
            blueprintMaxUses,
            blueprintGeneration,
            studyChance);

        _ui.SetUiState(table.Owner, CFBlueprintTableUiKey.Key, state);
    }

    private List<CFRequirementProgress> GetRequirementProgressForOp(
        CFBlueprintTableOperation operation,
        CFBlueprintTableComponent tableComp,
        HashSet<EntityUid> availableEntities)
    {
        var requirements = GetRequirementsForOperation(tableComp, operation);
        var progress = new List<CFRequirementProgress>(requirements.Count);

        for (var i = 0; i < requirements.Count; i++)
        {
            var req = requirements[i];
            var available = req.GetAvailableAmount(EntityManager, Proto, availableEntities);
            var required = req.GetRequiredAmount();
            progress.Add(new CFRequirementProgress(i, available, required));
        }

        return progress;
    }

    private static int GetNormalizedMaxUses(CFBlueprintComponent blueprint)
    {
        return Math.Max(blueprint.MaxUses, 0);
    }

    private static int GetNormalizedRemainingUses(CFBlueprintComponent blueprint)
    {
        var maxUses = GetNormalizedMaxUses(blueprint);
        return blueprint.UsesRemaining < 0
            ? maxUses
            : Math.Clamp(blueprint.UsesRemaining, 0, maxUses);
    }

    private void MergeStackIntoContainer(BaseContainer container, EntityUid item)
    {
        if (!TryComp(item, out StackComponent? newStack))
            return;

        foreach (var existing in container.ContainedEntities)
        {
            if (existing == item)
                continue;

            if (!TryComp(existing, out StackComponent? otherStack))
                continue;

            if (otherStack.StackTypeId != newStack.StackTypeId)
                continue;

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

    /// <summary>
    /// Gets blueprint work speed multiplier based on user's Intelligence stat.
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
}
