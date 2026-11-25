using Content.Shared.Actions;
using Content.Shared.Examine;
using Content.Shared.Hands.Components;
using Content.Shared.Prying.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Events;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared._Forge.Special;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Network;
using Robust.Shared.Timing;

namespace Content.Shared._Forge.PowerArmor;

/// <summary>
///     Shared system for Power Armor using mind transfer architecture.
///     When a pilot enters, their mind transfers to the armor entity.
///     The armor becomes the player's body with its own hands and inventory.
///     The pilot's original body is stored in a container inside the armor.
/// </summary>
public abstract class SharedCFPowerArmorSystem : EntitySystem
{
    [Dependency] protected readonly IGameTiming _timing = default!;
    [Dependency] protected readonly INetManager _net = default!;
    [Dependency] protected readonly SharedActionsSystem _actions = default!;
    [Dependency] protected readonly SharedAppearanceSystem _appearance = default!;
    [Dependency] protected readonly SharedAudioSystem _audio = default!;
    [Dependency] protected readonly SharedContainerSystem _container = default!;
    [Dependency] protected readonly SharedHandsSystem _hands = default!;
    [Dependency] protected readonly InventorySystem _inventory = default!;
    [Dependency] protected readonly SharedPopupSystem _popup = default!;
    [Dependency] protected readonly MovementSpeedModifierSystem _movement = default!;
    [Dependency] protected readonly SharedPointLightSystem _pointLight = default!;
    [Dependency] protected readonly SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CFPowerArmorComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<CFPowerArmorComponent, ComponentShutdown>(OnShutdown);

        // Container events (pilot body storage, battery, modules)
        SubscribeLocalEvent<CFPowerArmorComponent, EntInsertedIntoContainerMessage>(OnContainerInserted);
        SubscribeLocalEvent<CFPowerArmorComponent, EntRemovedFromContainerMessage>(OnContainerRemoved);

        // Movement and energy
        SubscribeLocalEvent<CFPowerArmorComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshMovementSpeed);
        SubscribeLocalEvent<CFPowerArmorComponent, MoveEvent>(OnMove);

        // Actions (performed by armor entity, which is now the player)
        SubscribeLocalEvent<CFPowerArmorComponent, CFPowerArmorToggleHatchActionEvent>(OnToggleHatchAction);
        SubscribeLocalEvent<CFPowerArmorComponent, CFPowerArmorToggleLightActionEvent>(OnToggleLightAction);

        // Prying - consume energy when prying doors/crates
        SubscribeLocalEvent<CFPowerArmorComponent, PriedEvent>(OnPried);

        // Examine - show what the armor is carrying (replaces Strippable)
        SubscribeLocalEvent<CFPowerArmorComponent, ExaminedEvent>(OnExamined);
    }

    private void OnStartup(Entity<CFPowerArmorComponent> ent, ref ComponentStartup args)
    {
        // Initialize all containers
        ent.Comp.PilotSlot = _container.EnsureContainer<ContainerSlot>(ent, ent.Comp.PilotSlotId);
        ent.Comp.BatterySlot = _container.EnsureContainer<ContainerSlot>(ent, ent.Comp.BatterySlotId);
        ent.Comp.ModuleContainer = _container.EnsureContainer<Container>(ent, ent.Comp.ModuleContainerId);

        // Ensure armor can move (it's now a controllable entity)
        EnsureComp<InputMoverComponent>(ent);

        UpdateAppearance(ent);
    }

    private void OnShutdown(Entity<CFPowerArmorComponent> ent, ref ComponentShutdown args)
    {
        // Note: Pilot ejection on shutdown is handled by server system
        // which needs to do mind transfer back to pilot body
    }

    private void OnContainerInserted(Entity<CFPowerArmorComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        // Dispatch to appropriate handler based on container ID
        if (args.Container.ID == ent.Comp.PilotSlotId)
        {
            OnPilotBodyInserted(ent, args.Entity);
        }
        else if (args.Container.ID == ent.Comp.BatterySlotId)
        {
            OnBatteryInserted(ent, args.Entity);
        }
    }

    private void OnContainerRemoved(Entity<CFPowerArmorComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        // Dispatch to appropriate handler based on container ID
        if (args.Container.ID == ent.Comp.PilotSlotId)
        {
            OnPilotBodyRemoved(ent, args.Entity);
        }
        else if (args.Container.ID == ent.Comp.BatterySlotId)
        {
            OnBatteryRemoved(ent, args.Entity);
        }
    }

    /// <summary>
    ///     Called when a pilot body is stored in the container.
    ///     Note: Mind transfer is handled by server system.
    /// </summary>
    protected virtual void OnPilotBodyInserted(Entity<CFPowerArmorComponent> ent, EntityUid pilotBody)
    {
        // Track the stored body reference
        ent.Comp.StoredPilotBody = pilotBody;
        Dirty(ent);

        // Grant SPECIAL action if pilot has the component
        // This allows pilot to access their stats menu while controlling the armor
        if (TryComp<CFSpecialComponent>(pilotBody, out var special))
        {
            _actions.AddAction(ent, ref ent.Comp.SpecialAction, special.ActionId);
        }

        // Grant toggle light action
        _actions.AddAction(ent, ref ent.Comp.ToggleLightAction, ent.Comp.ActionToggleLight);

        // Close hatch
        ent.Comp.IsOpen = false;
        UpdateAppearance(ent);

        // Play entry sound
        if (ent.Comp.EntrySound != null)
            _audio.PlayPredicted(ent.Comp.EntrySound, ent, ent);

        _movement.RefreshMovementSpeedModifiers(ent);
    }

    /// <summary>
    ///     Called when a pilot body is removed from the container.
    ///     Note: Mind transfer back is handled by server system.
    /// </summary>
    protected virtual void OnPilotBodyRemoved(Entity<CFPowerArmorComponent> ent, EntityUid pilotBody)
    {
        // Remove SPECIAL action from armor (if it was granted)
        if (ent.Comp.SpecialAction != null)
        {
            _actions.RemoveAction(ent.Owner, ent.Comp.SpecialAction);
            ent.Comp.SpecialAction = null;
        }

        // Remove toggle light action
        if (ent.Comp.ToggleLightAction != null)
        {
            _actions.RemoveAction(ent.Owner, ent.Comp.ToggleLightAction);
            ent.Comp.ToggleLightAction = null;
        }

        // Turn off light when pilot exits
        if (ent.Comp.LightEnabled)
        {
            ent.Comp.LightEnabled = false;
            _pointLight.SetEnabled(ent, false);
            UpdateAppearance(ent);
        }

        // Clear stored body reference
        ent.Comp.StoredPilotBody = null;
        ent.Comp.OriginalPilotName = null;
        Dirty(ent);

        // Play exit sound
        if (ent.Comp.ExitSound != null)
            _audio.PlayPredicted(ent.Comp.ExitSound, ent, pilotBody);

        _movement.RefreshMovementSpeedModifiers(ent);
    }

    /// <summary>
    ///     Called when a battery is inserted. Override in server to update energy stats.
    /// </summary>
    protected virtual void OnBatteryInserted(Entity<CFPowerArmorComponent> ent, EntityUid battery)
    {
    }

    /// <summary>
    ///     Called when a battery is removed. Override in server to clear energy stats.
    /// </summary>
    protected virtual void OnBatteryRemoved(Entity<CFPowerArmorComponent> ent, EntityUid battery)
    {
    }

    #region Movement and Energy

    private void OnRefreshMovementSpeed(Entity<CFPowerArmorComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        // No pilot body stored = armor is empty, no movement modifiers needed
        // (empty armor doesn't move on its own anyway)
        if (!ent.Comp.HasPilot)
            return;

        if (ent.Comp.IsBroken || ent.Comp.Energy <= 0)
        {
            args.ModifySpeed(ent.Comp.EmptyPowerSpeedMultiplier, ent.Comp.EmptyPowerSpeedMultiplier);
            return;
        }

        // Calculate speed based on battery level
        var energyPercent = ent.Comp.MaxEnergy > 0 ? ent.Comp.Energy / ent.Comp.MaxEnergy : 0;

        if (energyPercent <= ent.Comp.SpeedDegradeThreshold)
        {
            var normalizedEnergy = energyPercent / ent.Comp.SpeedDegradeThreshold;
            var speedMult = ent.Comp.EmptyPowerSpeedMultiplier +
                           (ent.Comp.FullPowerSpeedMultiplier - ent.Comp.EmptyPowerSpeedMultiplier) * normalizedEnergy;
            args.ModifySpeed(speedMult, speedMult);
        }
        else
        {
            args.ModifySpeed(ent.Comp.FullPowerSpeedMultiplier, ent.Comp.FullPowerSpeedMultiplier);
        }
    }

    private void OnMove(Entity<CFPowerArmorComponent> ent, ref MoveEvent args)
    {
        // Drain energy based on distance moved
        if (!ent.Comp.HasPilot || ent.Comp.Energy <= 0 || _net.IsClient)
            return;

        var distance = (args.NewPosition.Position - args.OldPosition.Position).Length();
        if (distance <= 0)
            return;

        var drain = distance * ent.Comp.MovementEnergyDrain;
        ent.Comp.Energy = MathF.Max(0, ent.Comp.Energy - drain);
        Dirty(ent);

        if (ent.Comp.MaxEnergy > 0 && ent.Comp.Energy / ent.Comp.MaxEnergy <= ent.Comp.SpeedDegradeThreshold)
        {
            _movement.RefreshMovementSpeedModifiers(ent);
        }
    }

    #endregion

    #region Actions

    private void OnToggleHatchAction(EntityUid uid, CFPowerArmorComponent comp, CFPowerArmorToggleHatchActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        args.Toggle = true;

        comp.IsOpen = !comp.IsOpen;
        Dirty(uid, comp);
        UpdateAppearance((uid, comp));

        var sound = comp.IsOpen ? comp.OpenSound : comp.CloseSound;
        if (sound != null)
            _audio.PlayPredicted(sound, uid, uid);
    }

    private void OnToggleLightAction(EntityUid uid, CFPowerArmorComponent comp, CFPowerArmorToggleLightActionEvent args)
    {
        if (args.Handled)
            return;

        // Can't toggle if broken or no energy
        if (comp.IsBroken || comp.Energy <= 0)
        {
            _popup.PopupClient(Loc.GetString("cf-power-armor-light-no-power"), uid, uid);
            return;
        }

        args.Handled = true;
        args.Toggle = true;

        comp.LightEnabled = !comp.LightEnabled;
        Dirty(uid, comp);

        // Update PointLight
        _pointLight.SetEnabled(uid, comp.LightEnabled);

        // Play sound
        var sound = comp.LightEnabled ? comp.LightOnSound : comp.LightOffSound;
        if (sound != null)
            _audio.PlayPredicted(sound, uid, uid);

        UpdateAppearance((uid, comp));
    }

    private void OnPried(Entity<CFPowerArmorComponent> ent, ref PriedEvent args)
    {
        // Only consume energy on server to avoid double-drain
        if (_net.IsClient)
            return;

        // No drain if already empty
        if (ent.Comp.Energy <= 0)
            return;

        ent.Comp.Energy = MathF.Max(0, ent.Comp.Energy - ent.Comp.PryEnergyDrain);
        Dirty(ent);

        // Check if we need to update speed due to low power
        if (ent.Comp.MaxEnergy > 0 && ent.Comp.Energy / ent.Comp.MaxEnergy <= ent.Comp.SpeedDegradeThreshold)
        {
            _movement.RefreshMovementSpeedModifiers(ent);
        }
    }

    #endregion

    #region Public Methods

    /// <summary>
    ///     Check if the armor has a pilot (body stored inside).
    /// </summary>
    public bool HasPilot(Entity<CFPowerArmorComponent> ent)
    {
        return ent.Comp.HasPilot;
    }

    /// <summary>
    ///     Check if a pilot can enter this armor.
    /// </summary>
    public bool CanInsert(Entity<CFPowerArmorComponent> ent, EntityUid pilot)
    {
        if (ent.Comp.IsBroken)
            return false;

        if (!ent.Comp.IsOpen)
            return false;

        if (HasPilot(ent))
            return false;

        return _container.CanInsert(pilot, ent.Comp.PilotSlot);
    }

    public void UpdateAppearance(Entity<CFPowerArmorComponent> ent)
    {
        if (!TryComp<AppearanceComponent>(ent, out var appearance))
            return;

        _appearance.SetData(ent, CFPowerArmorVisuals.Open, ent.Comp.IsOpen, appearance);
        _appearance.SetData(ent, CFPowerArmorVisuals.Broken, ent.Comp.IsBroken, appearance);
        _appearance.SetData(ent, CFPowerArmorVisuals.HelmetOff, ent.Comp.HelmetOff, appearance);

        // Light state: enabled AND has energy AND not broken
        var lightOn = ent.Comp.LightEnabled && ent.Comp.Energy > 0 && !ent.Comp.IsBroken;
        _appearance.SetData(ent, CFPowerArmorVisuals.Light, lightOn, appearance);
    }

    #endregion

    #region Examine

    private void OnExamined(Entity<CFPowerArmorComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        using (args.PushGroup(nameof(CFPowerArmorComponent)))
        {
            // Show pilot status
            if (ent.Comp.HasPilot)
            {
                var pilotName = ent.Comp.OriginalPilotName ?? Loc.GetString("cf-power-armor-examine-pilot-unknown");
                args.PushMarkup(Loc.GetString("cf-power-armor-examine-pilot", ("name", pilotName)));
            }
            else
            {
                args.PushMarkup(Loc.GetString("cf-power-armor-examine-empty"));
            }

            // Show battery status
            if (ent.Comp.MaxEnergy > 0)
            {
                var percent = (int)(ent.Comp.Energy / ent.Comp.MaxEnergy * 100);
                args.PushMarkup(Loc.GetString("cf-power-armor-examine-battery", ("percent", percent)));
            }
            else
            {
                args.PushMarkup(Loc.GetString("cf-power-armor-examine-no-battery"));
            }

            // Show what's in the armor's hands
            if (TryComp<HandsComponent>(ent, out var hands))
            {
                foreach (var handName in hands.Hands.Keys)
                {
                    if (_hands.GetHeldItem((ent, hands), handName) is { } held)
                    {
                        var itemName = Name(held);
                        args.PushMarkup(Loc.GetString("cf-power-armor-examine-hand",
                            ("hand", handName), ("item", itemName)));
                    }
                }
            }

            // Show what's in the armor's inventory
            if (TryComp<InventoryComponent>(ent, out var inventory))
            {
                var slots = _inventory.GetSlotEnumerator((ent, inventory));
                while (slots.NextItem(out var item, out var slot))
                {
                    var itemName = Name(item);
                    args.PushMarkup(Loc.GetString("cf-power-armor-examine-slot",
                        ("slot", slot.Name), ("item", itemName)));
                }
            }
        }
    }

    #endregion

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_net.IsClient)
            return;

        var query = EntityQueryEnumerator<CFPowerArmorComponent>();
        while (query.MoveNext(out var uid, out var armor))
        {
            if (!armor.HasPilot)
                continue;

            // Idle energy drain (increased when flashlight is on)
            if (armor.Energy > 0)
            {
                var drain = armor.IdleEnergyDrain;
                if (armor.LightEnabled)
                    drain += armor.LightEnergyDrain;

                armor.Energy = MathF.Max(0, armor.Energy - drain * frameTime);

                // Low power warning at 25%
                if (!armor.LowPowerWarningPlayed && armor.MaxEnergy > 0)
                {
                    var energyPercent = armor.Energy / armor.MaxEnergy;
                    if (energyPercent <= 0.25f && armor.LowPowerSound != null)
                    {
                        // Play sound to the armor entity (which is now the player)
                        _audio.PlayEntity(armor.LowPowerSound, uid, uid);
                        armor.LowPowerWarningPlayed = true;
                    }
                    else if (energyPercent > 0.25f)
                    {
                        armor.LowPowerWarningPlayed = false;
                    }
                }

                Dirty(uid, armor);
            }

            // Update movement speed if energy changed significantly
            if (armor.Energy <= 0 || (armor.MaxEnergy > 0 && armor.Energy / armor.MaxEnergy <= armor.SpeedDegradeThreshold))
            {
                _movement.RefreshMovementSpeedModifiers(uid);
            }

            // Auto-disable light when energy runs out
            if (armor.Energy <= 0 && armor.LightEnabled)
            {
                armor.LightEnabled = false;
                _pointLight.SetEnabled(uid, false);
                UpdateAppearance((uid, armor));
            }
        }
    }
}
