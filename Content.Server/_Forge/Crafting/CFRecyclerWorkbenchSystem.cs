using Content.Server.Administration.Logs;
using Content.Server.Popups;
using Content.Shared._Forge.Crafting.Components;
using Content.Shared._Forge.Crafting.Events;
using Content.Shared._Forge.Crafting.UI;
using Content.Shared.Database;
using Content.Shared.DoAfter;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Stacks;
using Content.Shared.UserInterface;
using Content.Shared.Whitelist;
using Robust.Server.GameObjects;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._Forge.Crafting;

/// <summary>
/// Server-side system for the Recycler Workbench.
/// Handles item insertion, batch disassembly via DoAfter, and resource output.
/// </summary>
public sealed class CFRecyclerWorkbenchSystem : EntitySystem
{
    [Dependency] private readonly UserInterfaceSystem _ui = null!;
    [Dependency] private readonly SharedAudioSystem _audio = null!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = null!;
    [Dependency] private readonly IAdminLogManager _adminLogger = null!;
    [Dependency] private readonly SharedHandsSystem _hands = null!;
    [Dependency] private readonly SharedContainerSystem _container = null!;
    [Dependency] private readonly SharedStackSystem _stack = null!;
    [Dependency] private readonly EntityWhitelistSystem _whitelist = null!;
    [Dependency] private readonly IPrototypeManager _proto = null!;
    [Dependency] private readonly IRobustRandom _random = null!;
    [Dependency] private readonly SharedInteractionSystem _interaction = null!;
    [Dependency] private readonly SharedTransformSystem _transform = null!;
    [Dependency] private readonly PopupSystem _popup = null!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CFRecyclerWorkbenchComponent, MapInitEvent>(OnMapInit);

        SubscribeLocalEvent<CFRecyclerWorkbenchComponent, EntInsertedIntoContainerMessage>(OnContainerChanged);
        SubscribeLocalEvent<CFRecyclerWorkbenchComponent, EntRemovedFromContainerMessage>(OnContainerChanged);
        SubscribeLocalEvent<CFRecyclerWorkbenchComponent, ContainerIsInsertingAttemptEvent>(OnContainerInsertAttempt);
        SubscribeLocalEvent<CFRecyclerWorkbenchComponent, ContainerIsRemovingAttemptEvent>(OnContainerRemoveAttempt);

        SubscribeLocalEvent<CFRecyclerWorkbenchComponent, InteractUsingEvent>(OnInteractUsing);

        SubscribeLocalEvent<CFRecyclerWorkbenchComponent, CFRecyclerInsertMessage>(OnInsertMessage);
        SubscribeLocalEvent<CFRecyclerWorkbenchComponent, CFRecyclerRemoveInputMessage>(OnRemoveInputMessage);
        SubscribeLocalEvent<CFRecyclerWorkbenchComponent, CFRecyclerExtractAllMessage>(OnExtractAllMessage);
        SubscribeLocalEvent<CFRecyclerWorkbenchComponent, CFRecyclerDisassembleMessage>(OnDisassembleMessage);

        SubscribeLocalEvent<CFRecyclerWorkbenchComponent, CFRecyclerDoAfterEvent>(OnRecycleFinished);

        SubscribeLocalEvent<CFRecyclerWorkbenchComponent, AfterActivatableUIOpenEvent>(OnAfterUIOpen);
    }

    #region Lifecycle

    private void OnMapInit(Entity<CFRecyclerWorkbenchComponent> ent, ref MapInitEvent args)
    {
        _container.EnsureContainer<Container>(ent, ent.Comp.InputContainerId);
        _container.EnsureContainer<Container>(ent, ent.Comp.OutputContainerId);
    }

    #endregion

    #region Container Events

    private void OnContainerChanged(Entity<CFRecyclerWorkbenchComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        QueueUIUpdate(ent);
    }

    private void OnContainerChanged(Entity<CFRecyclerWorkbenchComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        QueueUIUpdate(ent);
    }

    /// <summary>
    /// Prevents inserting items into the input container during active recycling.
    /// </summary>
    private void OnContainerInsertAttempt(Entity<CFRecyclerWorkbenchComponent> ent, ref ContainerIsInsertingAttemptEvent args)
    {
        if (!ent.Comp.IsRecycling)
            return;

        if (args.Container.ID == ent.Comp.InputContainerId)
            args.Cancel();
    }

    /// <summary>
    /// Prevents removing items from the input container during active recycling.
    /// </summary>
    private void OnContainerRemoveAttempt(Entity<CFRecyclerWorkbenchComponent> ent, ref ContainerIsRemovingAttemptEvent args)
    {
        if (!ent.Comp.IsRecycling)
            return;

        if (args.Container.ID == ent.Comp.InputContainerId)
            args.Cancel();
    }

    #endregion

    #region Interaction

    private void OnInteractUsing(Entity<CFRecyclerWorkbenchComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        if (TryInsertItem(ent, args.Used, args.User))
            args.Handled = true;
    }

    #endregion

    #region UI Messages

    private void OnAfterUIOpen(Entity<CFRecyclerWorkbenchComponent> ent, ref AfterActivatableUIOpenEvent args)
    {
        UpdateUIState(ent);
    }

    private void OnInsertMessage(Entity<CFRecyclerWorkbenchComponent> ent, ref CFRecyclerInsertMessage args)
    {
        var user = args.Actor;

        if (!_interaction.InRangeUnobstructed(user, ent.Owner))
            return;

        if (!_hands.TryGetActiveItem(user, out var heldItem))
            return;

        TryInsertItem(ent, heldItem.Value, user);
    }

    private void OnRemoveInputMessage(Entity<CFRecyclerWorkbenchComponent> ent, ref CFRecyclerRemoveInputMessage args)
    {
        if (ent.Comp.IsRecycling)
            return;

        var user = args.Actor;

        if (!_interaction.InRangeUnobstructed(user, ent.Owner))
            return;

        var targetNet = args.TargetEntity;

        if (!TryGetEntity(targetNet, out var target))
            return;

        if (!_container.TryGetContainer(ent, ent.Comp.InputContainerId, out var inputContainer))
            return;

        if (!inputContainer.Contains(target.Value))
            return;

        if (_container.Remove(target.Value, inputContainer))
            _hands.TryPickupAnyHand(user, target.Value, animateUser: true);

        UpdateUIState(ent);
    }

    private void OnExtractAllMessage(Entity<CFRecyclerWorkbenchComponent> ent, ref CFRecyclerExtractAllMessage args)
    {
        var user = args.Actor;

        if (!_interaction.InRangeUnobstructed(user, ent.Owner))
            return;

        if (!_container.TryGetContainer(ent, ent.Comp.OutputContainerId, out var outputContainer))
            return;

        var itemsToExtract = new List<EntityUid>(outputContainer.ContainedEntities);

        foreach (var item in itemsToExtract)
        {
            if (!_container.Remove(item, outputContainer))
                continue;

            _transform.SetCoordinates(item, Transform(ent).Coordinates);
        }

        UpdateUIState(ent);
    }

    private void OnDisassembleMessage(Entity<CFRecyclerWorkbenchComponent> ent, ref CFRecyclerDisassembleMessage args)
    {
        var user = args.Actor;

        if (!_interaction.InRangeUnobstructed(user, ent.Owner))
            return;

        if (ent.Comp.IsRecycling)
            return;

        if (!_container.TryGetContainer(ent, ent.Comp.InputContainerId, out var inputContainer))
            return;

        var itemCount = inputContainer.ContainedEntities.Count;
        if (itemCount == 0)
            return;

        var time = ent.Comp.BaseFixedTime + (itemCount * ent.Comp.BaseTimePerItem);
        time = Math.Min(time, ent.Comp.MaxRecycleTime);

        if (ent.Comp.RecycleSpeed > 0)
            time /= ent.Comp.RecycleSpeed;

        var doAfterArgs = new DoAfterArgs(EntityManager, user, TimeSpan.FromSeconds(time), new CFRecyclerDoAfterEvent(itemCount), ent, target: ent)
        {
            BreakOnMove = true,
            BlockDuplicate = true,
            CancelDuplicate = true,
            NeedHand = false,
        };

        if (_doAfter.TryStartDoAfter(doAfterArgs))
        {
            ent.Comp.IsRecycling = true;
            Dirty(ent);

            if (ent.Comp.RecycleSound != null)
                _audio.PlayPvs(ent.Comp.RecycleSound, ent);

            _adminLogger.Add(
                LogType.Action,
                LogImpact.Low,
                $"{ToPrettyString(user):user} started recycling {itemCount} item(s) at {ToPrettyString(ent):workbench}");
        }

        UpdateUIState(ent);
    }

    #endregion

    #region DoAfter

    private void OnRecycleFinished(Entity<CFRecyclerWorkbenchComponent> ent, ref CFRecyclerDoAfterEvent args)
    {
        ent.Comp.IsRecycling = false;
        Dirty(ent);

        if (args.Cancelled || args.Handled)
        {
            UpdateUIState(ent);
            return;
        }

        args.Handled = true;

        if (!_container.TryGetContainer(ent, ent.Comp.InputContainerId, out var inputContainer))
        {
            UpdateUIState(ent);
            return;
        }

        if (!_container.TryGetContainer(ent, ent.Comp.OutputContainerId, out var outputContainer))
        {
            UpdateUIState(ent);
            return;
        }

        // Validate that container contents haven't changed during DoAfter
        // This prevents exploits where items are added after DoAfter started
        if (inputContainer.ContainedEntities.Count != args.ItemCount)
        {
            UpdateUIState(ent);
            return;
        }

        var itemsToProcess = new List<EntityUid>(inputContainer.ContainedEntities);
        var totalOutputsSpawned = 0;

        foreach (var item in itemsToProcess)
        {
            if (!TryComp<CFRecyclableComponent>(item, out var recyclable))
            {
                continue;
            }

            var inputStackCount = 1;
            if (TryComp<StackComponent>(item, out var inputStack))
                inputStackCount = inputStack.Count;

            foreach (var output in recyclable.Outputs)
            {
                var totalCount = output.Count * inputStackCount;

                var actualCount = 0;
                if (output.Chance >= 1.0f)
                {
                    actualCount = totalCount;
                }
                else
                {
                    for (var i = 0; i < totalCount; i++)
                    {
                        if (_random.Prob(output.Chance))
                            actualCount++;
                    }
                }

                if (actualCount <= 0)
                    continue;

                var spawned = Spawn(output.ProtoId, Transform(ent).Coordinates);
                totalOutputsSpawned++;

                if (TryComp<StackComponent>(spawned, out var spawnedStack))
                {
                    _stack.SetCount(spawned, actualCount, spawnedStack);
                }
                else if (actualCount > 1)
                {
                    for (var i = 1; i < actualCount; i++)
                    {
                        var additional = Spawn(output.ProtoId, Transform(ent).Coordinates);
                        _container.Insert(additional, outputContainer);
                        MergeStackIntoContainer(outputContainer, additional);
                        totalOutputsSpawned++;
                    }
                }

                _container.Insert(spawned, outputContainer);
                MergeStackIntoContainer(outputContainer, spawned);
            }

            _container.Remove(item, inputContainer);
            QueueDel(item);
        }

        if (args.User is { } user)
        {
            _adminLogger.Add(
                LogType.Action,
                LogImpact.Low,
                $"{ToPrettyString(user):user} recycled {itemsToProcess.Count} item(s) into {totalOutputsSpawned} output(s) at {ToPrettyString(ent):workbench}");
        }

        UpdateUIState(ent);
    }

    #endregion

    #region Helpers

    private bool TryInsertItem(Entity<CFRecyclerWorkbenchComponent> ent, EntityUid item, EntityUid user)
    {
        if (ent.Comp.IsRecycling)
        {
            _popup.PopupEntity(Loc.GetString("cf-recycler-busy"), ent, user, PopupType.SmallCaution);
            return false;
        }

        if (ent.Comp.InputWhitelist != null && !_whitelist.IsValid(ent.Comp.InputWhitelist, item))
        {
            _popup.PopupEntity(Loc.GetString("cf-recycler-not-allowed"), ent, user, PopupType.SmallCaution);
            return false;
        }

        if (!HasComp<CFRecyclableComponent>(item))
        {
            _popup.PopupEntity(Loc.GetString("cf-recycler-not-recyclable"), ent, user, PopupType.SmallCaution);
            return false;
        }

        if (!_container.TryGetContainer(ent, ent.Comp.InputContainerId, out var inputContainer))
            return false;

        if (!_container.Insert(item, inputContainer))
            return false;

        MergeStackIntoContainer(inputContainer, item);

        _adminLogger.Add(
            LogType.Action,
            LogImpact.Low,
            $"{ToPrettyString(user):user} inserted {ToPrettyString(item):item} into recycler {ToPrettyString(ent):workbench}");

        UpdateUIState(ent);
        return true;
    }

    /// <summary>
    /// Attempts to merge a stackable item with existing stacks in the container.
    /// </summary>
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
                _container.Remove(item, container);
                QueueDel(item);
                return;
            }
        }
    }

    private void QueueUIUpdate(Entity<CFRecyclerWorkbenchComponent> ent)
    {
        UpdateUIState(ent);
    }

    private void UpdateUIState(Entity<CFRecyclerWorkbenchComponent> ent)
    {
        if (!_ui.IsUiOpen(ent.Owner, CFRecyclerWorkbenchUiKey.Key))
            return;

        var inputItems = new List<CFRecyclerInputEntry>();
        var outputItems = new List<CFRecyclerOutputEntry>();
        var estimatedOutputs = new List<CFRecyclerEstimatedOutput>();

        if (_container.TryGetContainer(ent, ent.Comp.InputContainerId, out var inputContainer))
        {
            foreach (var item in inputContainer.ContainedEntities)
            {
                var stackCount = 0;
                if (TryComp<StackComponent>(item, out var stack))
                    stackCount = stack.Count;

                var protoId = MetaData(item).EntityPrototype?.ID ?? string.Empty;
                inputItems.Add(new CFRecyclerInputEntry(
                    GetNetEntity(item),
                    Name(item),
                    protoId,
                    stackCount));
            }
        }

        if (_container.TryGetContainer(ent, ent.Comp.OutputContainerId, out var outputContainer))
        {
            foreach (var item in outputContainer.ContainedEntities)
            {
                var stackCount = 0;
                if (TryComp<StackComponent>(item, out var stack))
                    stackCount = stack.Count;

                var protoId = MetaData(item).EntityPrototype?.ID ?? string.Empty;
                outputItems.Add(new CFRecyclerOutputEntry(
                    GetNetEntity(item),
                    Name(item),
                    protoId,
                    stackCount));
            }
        }

        var estimatedDict = new Dictionary<string, (string Name, float Expected, int Guaranteed, int Max)>();

        if (inputContainer != null)
        {
            foreach (var item in inputContainer.ContainedEntities)
            {
                if (!TryComp<CFRecyclableComponent>(item, out var recyclable))
                    continue;

                var inputStackCount = 1;
                if (TryComp<StackComponent>(item, out var inputStack))
                    inputStackCount = inputStack.Count;

                foreach (var output in recyclable.Outputs)
                {
                    var totalCount = output.Count * inputStackCount;
                    var expected = totalCount * output.Chance;
                    var guaranteed = output.Chance >= 1.0f ? totalCount : 0;
                    var max = totalCount;

                    var protoIdStr = output.ProtoId.Id;

                    if (estimatedDict.TryGetValue(protoIdStr, out var existing))
                    {
                        estimatedDict[protoIdStr] = (
                            existing.Name,
                            existing.Expected + expected,
                            existing.Guaranteed + guaranteed,
                            existing.Max + max
                        );
                    }
                    else
                    {
                        var name = protoIdStr;
                        if (_proto.TryIndex<EntityPrototype>(protoIdStr, out var proto))
                            name = proto.Name;

                        estimatedDict[protoIdStr] = (name, expected, guaranteed, max);
                    }
                }
            }
        }

        foreach (var (protoId, values) in estimatedDict)
        {
            estimatedOutputs.Add(new CFRecyclerEstimatedOutput(
                protoId,
                values.Name,
                values.Expected,
                values.Guaranteed,
                values.Max));
        }

        var canRecycle = !ent.Comp.IsRecycling &&
                         inputContainer is { ContainedEntities.Count: > 0 };

        var state = new CFRecyclerWorkbenchUiState(
            GetNetEntity(ent),
            inputItems,
            outputItems,
            estimatedOutputs,
            ent.Comp.IsRecycling,
            canRecycle);

        _ui.SetUiState(ent.Owner, CFRecyclerWorkbenchUiKey.Key, state);
    }

    #endregion
}
