using System.Linq;
using Content.Server.DoAfter;
using Content.Server.Popups;
using Content.Shared._Forge.Crafting.Components;
using Content.Shared._Forge.Crafting.Events;
using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared._Forge.Crafting.UI;
using Content.Shared.DoAfter;
using Content.Shared.Mobs.Systems;
using Content.Shared._RMC14.Chemistry.Reagent;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.FixedPoint;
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

namespace Content.Server._Forge.Crafting;

/// <summary>
/// Server-side system for the Smelting Furnace.
/// Handles fuel consumption, temperature simulation, and casting logic.
/// </summary>
public sealed class CFSmeltingFurnaceSystem : EntitySystem
{
    [Dependency] private readonly SharedAudioSystem _audio = null!;
    [Dependency] private readonly SharedContainerSystem _container = null!;
    [Dependency] private readonly DoAfterSystem _doAfter = null!;
    [Dependency] private readonly SharedHandsSystem _hands = null!;
    [Dependency] private readonly MobStateSystem _mobState = null!;
    [Dependency] private readonly PopupSystem _popup = null!;
    [Dependency] private readonly IPrototypeManager _proto = null!;
    [Dependency] private readonly RMCReagentSystem _reagent = null!;
    [Dependency] private readonly SharedSolutionContainerSystem _solution = null!;
    [Dependency] private readonly SharedStackSystem _stack = null!;
    [Dependency] private readonly SharedTransformSystem _transform = null!;
    [Dependency] private readonly UserInterfaceSystem _ui = null!;
    [Dependency] private readonly EntityWhitelistSystem _whitelist = null!;

    /// <summary>
    /// Cached list of smelting recipes. Populated once at startup, refreshed on prototype reload.
    /// Avoids expensive EnumeratePrototypes call every UpdateUI.
    /// </summary>
    private List<CFSmeltingRecipePrototype> _cachedRecipes = new();

    public override void Initialize()
    {
        base.Initialize();

        CacheRecipes();
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);

        SubscribeLocalEvent<CFSmeltingFurnaceComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<CFSmeltingFurnaceComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<CFSmeltingFurnaceComponent, AfterActivatableUIOpenEvent>(OnAfterUiOpen);
        SubscribeLocalEvent<CFSmeltingFurnaceComponent, EntInsertedIntoContainerMessage>(OnContainerChanged);
        SubscribeLocalEvent<CFSmeltingFurnaceComponent, EntRemovedFromContainerMessage>(OnContainerChanged);
        SubscribeLocalEvent<CFSmeltingFurnaceComponent, InteractUsingEvent>(OnInteractUsing);

        SubscribeLocalEvent<CFSmeltingFurnaceComponent, CFSmeltingToggleMessage>(OnToggle);
        SubscribeLocalEvent<CFSmeltingFurnaceComponent, CFSmeltingInsertInputMessage>(OnInsertInput);
        SubscribeLocalEvent<CFSmeltingFurnaceComponent, CFSmeltingInsertFuelMessage>(OnInsertFuel);
        SubscribeLocalEvent<CFSmeltingFurnaceComponent, CFSmeltingRemoveInputMessage>(OnRemoveInput);
        SubscribeLocalEvent<CFSmeltingFurnaceComponent, CFSmeltingRemoveFuelMessage>(OnRemoveFuel);
        SubscribeLocalEvent<CFSmeltingFurnaceComponent, CFSmeltingCastMessage>(OnCast);
        SubscribeLocalEvent<CFSmeltingFurnaceComponent, CFSmeltingSelectRecipeMessage>(OnSelectRecipe);

        SubscribeLocalEvent<CFSmeltingFurnaceComponent, CFSmeltingCastDoAfterEvent>(OnCastFinished);
    }

    private void OnMapInit(Entity<CFSmeltingFurnaceComponent> ent, ref MapInitEvent args)
    {
        _container.EnsureContainer<Container>(ent, ent.Comp.InputContainerId);
        _container.EnsureContainer<Container>(ent, ent.Comp.FuelContainerId);
        _solution.EnsureSolution(ent.Owner, ent.Comp.LiquidFuelSolutionId, out _);
        _solution.EnsureSolution(ent.Owner, ent.Comp.CrucibleSolutionId, out _, FixedPoint2.New(ent.Comp.CrucibleMaxVolume));
    }

    private void OnStartup(Entity<CFSmeltingFurnaceComponent> ent, ref ComponentStartup args)
    {
        UpdateUI(ent);
    }

    private void OnAfterUiOpen(Entity<CFSmeltingFurnaceComponent> ent, ref AfterActivatableUIOpenEvent args)
    {
        UpdateUI(ent);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<CFSmeltingFurnaceActiveComponent, CFSmeltingFurnaceComponent>();
        while (query.MoveNext(out var uid, out var _, out var comp))
        {
            comp.AccumulatedTime += frameTime;
            if (comp.AccumulatedTime < 1f)
                continue;

            var deltaTime = comp.AccumulatedTime;
            comp.AccumulatedTime = 0f;

            if (comp.IsLit)
            {
                var consumed = false;

                if (_solution.TryGetSolution(uid, comp.LiquidFuelSolutionId, out var liquidFuelSol) &&
                    liquidFuelSol.Value.Comp.Solution.Volume > 0)
                {
                    var amountToConsume = FixedPoint2.New(comp.LiquidFuelConsumptionRate * deltaTime);
                    var split = _solution.SplitSolution(liquidFuelSol.Value, amountToConsume);
                    if (split.Volume > 0)
                        consumed = true;
                }

                if (!consumed)
                {
                    if (comp.SolidFuelBurnTimeRemaining > 0)
                    {
                        comp.SolidFuelBurnTimeRemaining -= deltaTime;
                        consumed = true;
                    }
                    else if (_container.TryGetContainer(uid, comp.FuelContainerId, out var fuelContainer) &&
                             fuelContainer.ContainedEntities.Count > 0)
                    {
                        var fuelItem = fuelContainer.ContainedEntities[0];
                        var (burnTime, heatMultiplier) = GetFuelProperties(fuelItem);

                        if (TryComp<StackComponent>(fuelItem, out var stack))
                        {
                            _stack.SetCount(fuelItem, stack.Count - 1, stack);
                            if (stack.Count <= 0)
                                QueueDel(fuelItem);
                        }
                        else
                        {
                            _container.Remove(fuelItem, fuelContainer);
                            QueueDel(fuelItem);
                        }

                        comp.SolidFuelBurnTimeRemaining += burnTime;
                        comp.CurrentHeatMultiplier = heatMultiplier;
                        consumed = true;
                    }
                }

                if (!consumed)
                {
                    comp.IsLit = false;
                }
            }

            if (comp.IsLit)
            {
                if (comp.CurrentTemperature < comp.MaxTemperature)
                {
                    comp.CurrentTemperature += comp.HeatingRate * comp.CurrentHeatMultiplier * deltaTime;
                    if (comp.CurrentTemperature > comp.MaxTemperature)
                        comp.CurrentTemperature = comp.MaxTemperature;
                }
            }
            else
            {
                if (comp.CurrentTemperature > comp.AmbientTemperature)
                {
                    var coolingRate = comp.CoolingRate * comp.ExtinguishedCoolingMultiplier;
                    comp.CurrentTemperature -= coolingRate * deltaTime;
                    if (comp.CurrentTemperature < comp.AmbientTemperature)
                        comp.CurrentTemperature = comp.AmbientTemperature;
                }
            }

            ProcessContinuousSmelting((uid, comp), deltaTime);

            var isIdle = !comp.IsLit && Math.Abs(comp.CurrentTemperature - comp.AmbientTemperature) < 0.1f;
            if (isIdle)
            {
                RemComp<CFSmeltingFurnaceActiveComponent>(uid);
            }

            if (ShouldUpdateUI((uid, comp)))
            {
                Dirty(uid, comp);
                UpdateUI((uid, comp));
            }
        }
    }

    /// <summary>
    /// Checks if furnace state changed enough to warrant a UI update.
    /// Updates tracking fields if UI should be updated.
    /// </summary>
    private bool ShouldUpdateUI(Entity<CFSmeltingFurnaceComponent> ent)
    {
        var comp = ent.Comp;

        var shouldUpdate = MathF.Abs(comp.CurrentTemperature - comp.LastSyncedTemperature) > 5f // Temperature changed by more than 5K
                           || comp.IsLit != comp.LastSyncedIsLit // IsLit state changed
                           || MathF.Abs(comp.SolidFuelBurnTimeRemaining - comp.LastSyncedFuelTime) > 2f; // Fuel time changed significantly

        var inputCount = 0;
        if (_container.TryGetContainer(ent, comp.InputContainerId, out var inputContainer))
        {
            inputCount = inputContainer.ContainedEntities.Count;
            shouldUpdate |= inputCount != comp.LastSyncedInputCount;
        }

        var crucibleVol = 0f;
        if (_solution.TryGetSolution(ent.Owner, comp.CrucibleSolutionId, out var crucibleSol))
        {
            crucibleVol = (float)crucibleSol.Value.Comp.Solution.Volume;
            shouldUpdate |= MathF.Abs(crucibleVol - comp.LastSyncedCrucibleVolume) > 1f;
        }

        if (shouldUpdate)
        {
            comp.LastSyncedTemperature = comp.CurrentTemperature;
            comp.LastSyncedIsLit = comp.IsLit;
            comp.LastSyncedFuelTime = comp.SolidFuelBurnTimeRemaining;
            comp.LastSyncedInputCount = inputCount;
            comp.LastSyncedCrucibleVolume = crucibleVol;
        }

        return shouldUpdate;
    }

    #region Interaction / Event Handlers

    private void OnInteractUsing(Entity<CFSmeltingFurnaceComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        if (TryInsert(ent, args.Used, args.User))
            args.Handled = true;
    }

    private void OnContainerChanged(Entity<CFSmeltingFurnaceComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        UpdateUI(ent);
    }

    private void OnContainerChanged(Entity<CFSmeltingFurnaceComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        UpdateUI(ent);
    }

    #endregion

    #region UI Handlers

    private void OnToggle(Entity<CFSmeltingFurnaceComponent> ent, ref CFSmeltingToggleMessage args)
    {
        if (!ent.Comp.IsLit && !HasFuelAvailable(ent))
        {
            _popup.PopupEntity(Loc.GetString("cf-furnace-fuel-empty"), ent, args.Actor, PopupType.SmallCaution);
            return;
        }

        ent.Comp.IsLit = !ent.Comp.IsLit;

        if (ent.Comp.IsLit)
            EnsureComp<CFSmeltingFurnaceActiveComponent>(ent);

        if (ent.Comp.IsLit && ent.Comp.IgniteSound != null)
            _audio.PlayPvs(ent.Comp.IgniteSound, ent);

        Dirty(ent);
        UpdateUI(ent);
    }

    /// <summary>
    /// Checks if the furnace has any fuel available (solid or liquid).
    /// </summary>
    private bool HasFuelAvailable(Entity<CFSmeltingFurnaceComponent> ent)
    {
        if (ent.Comp.SolidFuelBurnTimeRemaining > 0)
            return true;

        if (_container.TryGetContainer(ent, ent.Comp.FuelContainerId, out var fuelContainer) &&
            fuelContainer.ContainedEntities.Count > 0)
            return true;

        if (_solution.TryGetSolution(ent.Owner, ent.Comp.LiquidFuelSolutionId, out var liquidFuelSol) &&
            liquidFuelSol.Value.Comp.Solution.Volume > 0)
            return true;

        return false;
    }

    private void OnInsertInput(Entity<CFSmeltingFurnaceComponent> ent, ref CFSmeltingInsertInputMessage args)
    {
        if (!_hands.TryGetActiveItem(args.Actor, out var held))
        {
            _popup.PopupEntity(Loc.GetString("cf-workbench-no-held"), ent, args.Actor, PopupType.SmallCaution);
            return;
        }

        if (ent.Comp.InputWhitelist != null && !_whitelist.IsValid(ent.Comp.InputWhitelist, held.Value))
        {
            _popup.PopupEntity(Loc.GetString("cf-furnace-item-not-allowed"), ent, args.Actor, PopupType.SmallCaution);
            return;
        }

        if (ent.Comp.InputWhitelist == null && !HasComp<CFSmeltableComponent>(held.Value))
        {
            _popup.PopupEntity(Loc.GetString("cf-furnace-not-smeltable"), ent, args.Actor, PopupType.SmallCaution);
            return;
        }

        if (_container.TryGetContainer(ent, ent.Comp.InputContainerId, out var inputContainer))
            _container.Insert(held.Value, inputContainer);
    }

    private void OnInsertFuel(Entity<CFSmeltingFurnaceComponent> ent, ref CFSmeltingInsertFuelMessage args)
    {
        if (!_hands.TryGetActiveItem(args.Actor, out var held))
        {
            _popup.PopupEntity(Loc.GetString("cf-workbench-no-held"), ent, args.Actor, PopupType.SmallCaution);
            return;
        }

        if (ent.Comp.SolidFuelWhitelist != null)
        {
            if (!_whitelist.IsValid(ent.Comp.SolidFuelWhitelist, held.Value))
            {
                _popup.PopupEntity(Loc.GetString("cf-furnace-item-not-allowed"), ent, args.Actor, PopupType.SmallCaution);
                return;
            }
        }
        else if (!HasComp<CFSolidFuelComponent>(held.Value))
        {
            _popup.PopupEntity(Loc.GetString("cf-furnace-not-fuel"), ent, args.Actor, PopupType.SmallCaution);
            return;
        }

        if (_container.TryGetContainer(ent, ent.Comp.FuelContainerId, out var fuelContainer))
            _container.Insert(held.Value, fuelContainer);
    }

    private void OnRemoveInput(Entity<CFSmeltingFurnaceComponent> ent, ref CFSmeltingRemoveInputMessage args)
    {
        _popup.PopupEntity(Loc.GetString("cf-furnace-cannot-remove-input"), ent, args.Actor, PopupType.SmallCaution);
    }

    private void OnRemoveFuel(Entity<CFSmeltingFurnaceComponent> ent, ref CFSmeltingRemoveFuelMessage args)
    {
        RemoveFromContainer(ent, ent.Comp.FuelContainerId, args.TargetEntity, args.Actor);
    }

    private void RemoveFromContainer(
        Entity<CFSmeltingFurnaceComponent> ent,
        string containerId,
        NetEntity targetNet,
        EntityUid user)
    {
        if (!_container.TryGetContainer(ent, containerId, out var container))
            return;

        if (!TryGetEntity(targetNet, out var target) || !container.Contains(target.Value))
            return;

        _container.Remove(target.Value, container);
        _hands.TryPickupAnyHand(user, target.Value);
    }

    private void OnSelectRecipe(Entity<CFSmeltingFurnaceComponent> ent, ref CFSmeltingSelectRecipeMessage args)
    {
        ent.Comp.SelectedRecipe = args.RecipeId;
        Dirty(ent);
        UpdateUI(ent);
    }

    private void OnCast(Entity<CFSmeltingFurnaceComponent> ent, ref CFSmeltingCastMessage args)
    {
        if (ent.Comp.IsCasting)
            return;

        var user = args.Actor;

        if (_mobState.IsIncapacitated(user))
        {
            _popup.PopupEntity(Loc.GetString("cf-access-warning-incapacitated"), ent, user, PopupType.MediumCaution);
            return;
        }

        if (!_proto.TryIndex<CFSmeltingRecipePrototype>(args.RecipeId, out var recipe))
            return;

        if (ent.Comp.CurrentTemperature < recipe.MinimumCastTemperature)
        {
            _popup.PopupEntity(Loc.GetString("cf-furnace-too-cold"), ent, user, PopupType.MediumCaution);
            return;
        }

        if (!_solution.TryGetSolution(ent.Owner, ent.Comp.CrucibleSolutionId, out var crucibleSol))
            return;

        var crucible = crucibleSol.Value.Comp.Solution;

        foreach (var req in recipe.Reagents)
        {
            var reagentId = new ReagentId(req.Reagent.Id, null);
            var available = crucible.GetReagentQuantity(reagentId);
            if (available < req.Amount)
                return; // Not enough

            if (!_reagent.TryIndex(req.Reagent, out var reagent) ||
                !IsMolten(reagent, ent.Comp.CurrentTemperature))
            {
                _popup.PopupEntity(
                    Loc.GetString("cf-furnace-reagent-solidified", ("reagent", req.Reagent)),
                    ent,
                    user,
                    PopupType.MediumCaution);
                return;
            }
        }

        var duration = TimeSpan.FromSeconds(recipe.CastTime ?? ent.Comp.CastTime);

        var doAfterArgs = new DoAfterArgs(
            EntityManager,
            user,
            duration,
            new CFSmeltingCastDoAfterEvent(args.RecipeId),
            ent.Owner,
            ent.Owner)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
            BlockDuplicate = true
        };

        if (_doAfter.TryStartDoAfter(doAfterArgs))
        {
            ent.Comp.IsCasting = true;
            ent.Comp.CastingRecipeId = args.RecipeId;
            Dirty(ent);

            if (ent.Comp.CastSound != null)
                _audio.PlayPvs(ent.Comp.CastSound, ent);

            UpdateUI(ent);
        }
    }

    /// <summary>
    /// Handles the DoAfter completion for casting.
    /// </summary>
    private void OnCastFinished(Entity<CFSmeltingFurnaceComponent> ent, ref CFSmeltingCastDoAfterEvent args)
    {
        ent.Comp.IsCasting = false;
        ent.Comp.CastingRecipeId = null;
        Dirty(ent);
        UpdateUI(ent);

        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;

        ExecuteCasting(ent, args.RecipeId);
    }

    /// <summary>
    /// Completes the casting operation - consumes reagents and spawns the result item.
    /// </summary>
    private void ExecuteCasting(Entity<CFSmeltingFurnaceComponent> ent, ProtoId<CFSmeltingRecipePrototype> recipeId)
    {
        if (!_proto.TryIndex(recipeId, out var recipe))
            return;

        if (!_solution.TryGetSolution(ent.Owner, ent.Comp.CrucibleSolutionId, out var crucibleSol))
            return;

        var crucible = crucibleSol.Value.Comp.Solution;
        foreach (var req in recipe.Reagents)
        {
            var reagentProtoId = new ReagentId(req.Reagent.Id, null);
            var available = crucible.GetReagentQuantity(reagentProtoId);
            if (available < req.Amount)
                return;
        }

        foreach (var req in recipe.Reagents)
        {
            _solution.RemoveReagent(crucibleSol.Value, req.Reagent, req.Amount);
        }

        var coords = _transform.GetMoverCoordinates(ent);
        for (var i = 0; i < recipe.ResultCount; i++)
        {
            Spawn(recipe.Result, coords);
        }
    }

    #endregion

    #region Continuous Smelting

    /// <summary>
    /// Processes continuous smelting - transfers reagents from input items to crucible gradually.
    /// Called once per second from the Update loop for active furnaces.
    /// </summary>
    private void ProcessContinuousSmelting(Entity<CFSmeltingFurnaceComponent> ent, float deltaTime)
    {
        if (ent.Comp.CurrentTemperature <= ent.Comp.AmbientTemperature + 10f)
            return;

        if (!_container.TryGetContainer(ent, ent.Comp.InputContainerId, out var inputContainer))
            return;
        if (!_solution.TryGetSolution(ent.Owner, ent.Comp.CrucibleSolutionId, out var crucibleSol))
            return;

        var crucible = crucibleSol.Value.Comp.Solution;
        if (crucible.AvailableVolume <= 0)
            return;

        var rateThisTick = FixedPoint2.New(ent.Comp.SmeltRatePerSecond * deltaTime);
        var remainingRate = rateThisTick;

        var entities = inputContainer.ContainedEntities;
        for (var i = 0; i < entities.Count && remainingRate > 0; i++)
        {
            var item = entities[i];

            if (!TryComp<CFSmeltableComponent>(item, out var smeltable))
                continue;

            if (smeltable.MinimumSmeltTemperature > 0 &&
                ent.Comp.CurrentTemperature < smeltable.MinimumSmeltTemperature)
                continue;

            if (!_solution.TryGetSolution(item, smeltable.SolutionName, out var itemSol))
                continue;

            var soln = itemSol.Value.Comp.Solution;
            if (soln.Volume <= 0)
            {
                if (smeltable.ConsumeOnSmelt)
                    QueueDel(item);
                continue;
            }

            var stackCount = TryComp<StackComponent>(item, out var stack) ? stack.Count : 1;
            var volumePerItem = (float)soln.Volume;

            if (volumePerItem <= 0)
                continue;

            var totalVolume = volumePerItem * stackCount;

            var canTransfer = FixedPoint2.Min(remainingRate, FixedPoint2.New(totalVolume), crucible.AvailableVolume);
            if (canTransfer <= 0)
                continue;

            var scale = (float)canTransfer / volumePerItem * smeltable.RecoveryRate;
            foreach (var reagent in soln.Contents)
            {
                var amount = reagent.Quantity * scale;
                if (amount > FixedPoint2.Zero)
                    _solution.TryAddReagent(crucibleSol.Value, reagent.Reagent, amount, out _);
            }

            remainingRate -= canTransfer;

            smeltable.AccumulatedSmeltVolume += (float)canTransfer;

            var itemsConsumed = Math.Min(
                (int)MathF.Floor(smeltable.AccumulatedSmeltVolume / volumePerItem),
                stackCount
            );

            if (itemsConsumed > 0)
            {
                smeltable.AccumulatedSmeltVolume -= itemsConsumed * volumePerItem;

                var newStackCount = stackCount - itemsConsumed;

                if (newStackCount <= 0)
                {
                    smeltable.AccumulatedSmeltVolume = 0;
                    if (smeltable.ConsumeOnSmelt)
                        QueueDel(item);
                }
                else if (stack != null)
                {
                    _stack.SetCount(item, newStackCount, stack);
                }
            }
        }
    }

    #endregion

    #region Helpers

    private bool IsMolten(Reagent reagent, float temp)
    {
        return temp >= (reagent.MeltingPoint ?? 0);
    }

    private (float BurnTime, float HeatMultiplier) GetFuelProperties(EntityUid item)
    {
        if (TryComp<CFSolidFuelComponent>(item, out var fuel))
            return (fuel.BurnTime, fuel.HeatMultiplier);

        return (30f, 1f);
    }

    private bool TryInsert(Entity<CFSmeltingFurnaceComponent> ent, EntityUid item, EntityUid user)
    {
        var isFuel = ent.Comp.SolidFuelWhitelist != null
            ? _whitelist.IsValid(ent.Comp.SolidFuelWhitelist, item)
            : HasComp<CFSolidFuelComponent>(item);

        if (isFuel)
        {
            if (_container.TryGetContainer(ent, ent.Comp.FuelContainerId, out var fuelContainer) &&
                _container.Insert(item, fuelContainer))
            {
                return true;
            }
        }

        if (ent.Comp.InputWhitelist != null && !_whitelist.IsValid(ent.Comp.InputWhitelist, item))
        {
            _popup.PopupEntity(Loc.GetString("cf-furnace-item-not-allowed"), ent, user, PopupType.SmallCaution);
            return false;
        }

        if (ent.Comp.InputWhitelist == null && !HasComp<CFSmeltableComponent>(item))
        {
            _popup.PopupEntity(Loc.GetString("cf-furnace-not-smeltable"), ent, user, PopupType.SmallCaution);
            return false;
        }

        if (_container.TryGetContainer(ent, ent.Comp.InputContainerId, out var inputContainer) &&
            _container.Insert(item, inputContainer))
        {
            return true;
        }

        return false;
    }

    private void UpdateUI(Entity<CFSmeltingFurnaceComponent> ent)
    {
        if (!_ui.IsUiOpen(ent.Owner, CFSmeltingFurnaceUiKey.Key))
            return;

        var inputItems = new List<CFSmeltingInputEntry>();
        if (_container.TryGetContainer(ent, ent.Comp.InputContainerId, out var inputContainer))
        {
            foreach (var item in inputContainer.ContainedEntities)
            {
                var stackCount = TryComp<StackComponent>(item, out var stack) ? stack.Count : 1;
                inputItems.Add(new CFSmeltingInputEntry(
                    GetNetEntity(item),
                    Name(item),
                    MetaData(item).EntityPrototype?.ID ?? "",
                    stackCount,
                    new List<CFSmeltingReagentPreview>()));
            }
        }

        var fuelItems = new List<CFSmeltingFuelEntry>();
        if (_container.TryGetContainer(ent, ent.Comp.FuelContainerId, out var fuelContainer))
        {
            foreach (var item in fuelContainer.ContainedEntities)
            {
                var stackCount = TryComp<StackComponent>(item, out var stack) ? stack.Count : 1;
                fuelItems.Add(new CFSmeltingFuelEntry(
                    GetNetEntity(item),
                    Name(item),
                    MetaData(item).EntityPrototype?.ID ?? "",
                    stackCount,
                    GetFuelProperties(item).BurnTime));
            }
        }

        var crucibleContents = new List<CFSmeltingCrucibleEntry>();
        if (_solution.TryGetSolution(ent.Owner, ent.Comp.CrucibleSolutionId, out var crucibleSol))
        {
            foreach (var quantity in crucibleSol.Value.Comp.Solution.Contents)
            {
                _reagent.TryIndex(quantity.Reagent, out var reagent);
                var molten = reagent != null && IsMolten(reagent, ent.Comp.CurrentTemperature);
                crucibleContents.Add(new CFSmeltingCrucibleEntry(
                    quantity.Reagent.Prototype,
                    reagent?.LocalizedName ?? quantity.Reagent.Prototype,
                    quantity.Quantity,
                    reagent?.MeltingPoint,
                    molten));
            }
        }

        var recipes = new List<CFSmeltingRecipeEntry>();
        foreach (var recipe in _cachedRecipes)
        {
            var canCast = true;
            string? reason = null;

            var requiredReagents = new List<CFSmeltingRecipeReagentDisplay>();
            foreach (var req in recipe.Reagents)
            {
                _reagent.TryIndex(req.Reagent, out var reagentProto);
                requiredReagents.Add(new CFSmeltingRecipeReagentDisplay(
                    reagentProto?.LocalizedName ?? req.Reagent.Id,
                    req.Amount));
            }

            if (ent.Comp.CurrentTemperature < recipe.MinimumCastTemperature)
            {
                canCast = false;
                reason = "Too Cold";
            }
            else if (crucibleSol != null)
            {
                foreach (var req in recipe.Reagents)
                {
                    var reagentId = new ReagentId(req.Reagent.Id, null);
                    var amt = crucibleSol.Value.Comp.Solution.GetReagentQuantity(reagentId);
                    if (amt < req.Amount)
                    {
                        canCast = false;
                        reason = "Missing Reagents";
                        break;
                    }

                    _reagent.TryIndex(req.Reagent, out var rp);
                    if (rp != null && !IsMolten(rp, ent.Comp.CurrentTemperature))
                    {
                        canCast = false;
                        reason = "Reagent Solidified";
                        break;
                    }
                }
            }

            recipes.Add(new CFSmeltingRecipeEntry(
                recipe.ID,
                recipe.Name ?? recipe.ID,
                recipe.Description,
                recipe.Result,
                recipe.ResultCount,
                canCast,
                reason,
                requiredReagents));
        }

        var liquidFuelVolume = _solution.TryGetSolution(ent.Owner, ent.Comp.LiquidFuelSolutionId, out var liquidFuel)
            ? liquidFuel.Value.Comp.Solution.Volume
            : FixedPoint2.Zero;

        var crucibleVolume = crucibleSol?.Comp.Solution.Volume ?? FixedPoint2.Zero;
        var crucibleMaxVolume = crucibleSol?.Comp.Solution.MaxVolume ?? FixedPoint2.New(ent.Comp.CrucibleMaxVolume);

        var state = new CFSmeltingFurnaceUiState(
            GetNetEntity(ent),
            ent.Comp.CurrentTemperature,
            ent.Comp.MaxTemperature,
            ent.Comp.IsLit,
            ent.Comp.IsCasting,
            ent.Comp.SolidFuelBurnTimeRemaining,
            liquidFuelVolume,
            crucibleVolume,
            crucibleMaxVolume,
            inputItems,
            fuelItems,
            crucibleContents,
            recipes,
            ent.Comp.SelectedRecipe);

        _ui.SetUiState(ent.Owner, CFSmeltingFurnaceUiKey.Key, state);
    }

    #endregion

    #region Recipe Caching

    /// <summary>
    /// Caches all smelting recipe prototypes to avoid repeated enumeration.
    /// </summary>
    private void CacheRecipes()
    {
        _cachedRecipes = _proto.EnumeratePrototypes<CFSmeltingRecipePrototype>().ToList();
    }

    /// <summary>
    /// Refreshes recipe cache when prototypes are reloaded (hot reload during development).
    /// </summary>
    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<CFSmeltingRecipePrototype>())
            CacheRecipes();
    }

    #endregion
}
