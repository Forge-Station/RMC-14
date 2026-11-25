using Content.Server.Mind;
using Content.Server.Mind.Commands;
using Content.Server.Popups;
using Content.Server.Power.Components;
using Content.Shared._Forge.PowerArmor;
using Content.Shared.DoAfter;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Tools.Systems;
using Content.Shared.UserInterface;
using Content.Shared.Verbs;
using Content.Shared.Whitelist;
using Robust.Server.GameObjects;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.PowerArmor;

/// <summary>
///     Server-side Power Armor system handling mind transfer entry/exit,
///     battery management, module installation, and UI.
///     Uses mind transfer: player's mind moves to the armor, original body stored inside.
/// </summary>
public sealed class CFPowerArmorSystem : SharedCFPowerArmorSystem
{
    [Dependency] private readonly EntityWhitelistSystem _whitelist = default!;
    [Dependency] private readonly InventorySystem _inventorySystem = default!;
    [Dependency] private readonly MetaDataSystem _metaData = default!;
    [Dependency] private readonly MindSystem _mind = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly SharedToolSystem _tool = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CFPowerArmorComponent, InteractUsingEvent>(OnInteractUsing);
        SubscribeLocalEvent<CFPowerArmorComponent, InteractHandEvent>(OnInteractHand);
        SubscribeLocalEvent<CFPowerArmorComponent, GetVerbsEvent<AlternativeVerb>>(OnGetAlternativeVerbs);

        SubscribeLocalEvent<CFPowerArmorComponent, CFPowerArmorOpenDoAfterEvent>(OnOpenDoAfter);
        SubscribeLocalEvent<CFPowerArmorComponent, CFPowerArmorForceOpenDoAfterEvent>(OnForceOpenDoAfter);
        SubscribeLocalEvent<CFPowerArmorComponent, CFPowerArmorEntryDoAfterEvent>(OnEntryDoAfter);
        SubscribeLocalEvent<CFPowerArmorComponent, CFPowerArmorExitDoAfterEvent>(OnExitDoAfter);
        SubscribeLocalEvent<CFPowerArmorComponent, CFPowerArmorExtractPilotDoAfterEvent>(OnExtractPilotDoAfter);
        SubscribeLocalEvent<CFPowerArmorComponent, CFPowerArmorRemoveBatteryKeyDoAfterEvent>(OnRemoveBatteryKeyDoAfter);
        SubscribeLocalEvent<CFPowerArmorComponent, CFPowerArmorRemoveBatteryCrowbarDoAfterEvent>(OnRemoveBatteryCrowbarDoAfter);
        SubscribeLocalEvent<CFPowerArmorComponent, CFPowerArmorInstallModuleDoAfterEvent>(OnInstallModuleDoAfter);

        SubscribeLocalEvent<CFPowerArmorComponent, BoundUIOpenedEvent>(OnBoundUIOpened);
        SubscribeLocalEvent<CFPowerArmorComponent, CFPowerArmorRemoveModuleMessage>(OnRemoveModuleMessage);

        SubscribeLocalEvent<CFPowerArmorComponent, CFPowerArmorExitActionEvent>(OnExitActionServer);
        SubscribeLocalEvent<CFPowerArmorComponent, CFPowerArmorInventoryActionEvent>(OnInventoryActionServer);
    }

    #region Interaction Handlers

    private void OnInteractUsing(Entity<CFPowerArmorComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        var used = args.Used;

        // Battery insertion
        if (TryComp<BatteryComponent>(used, out var battery))
        {
            if (ent.Comp.BatterySlot.ContainedEntity != null)
            {
                _popup.PopupEntity("The Power Armor already has a battery!", ent, args.User);
                return;
            }

            if (ent.Comp.BatteryWhitelist != null && !_whitelist.IsValid(ent.Comp.BatteryWhitelist, used))
            {
                _popup.PopupEntity("This battery is not compatible!", ent, args.User);
                return;
            }

            if (_container.Insert(used, ent.Comp.BatterySlot))
            {
                _popup.PopupEntity("You insert the battery into the Power Armor.", ent, args.User);
                args.Handled = true;
            }
            return;
        }

        // Battery removal with key tool
        if (_tool.HasQuality(used, "CFPowerArmorKey"))
        {
            if (ent.Comp.BatterySlot.ContainedEntity == null)
            {
                _popup.PopupEntity("There's no battery to remove!", ent, args.User);
                return;
            }

            var doAfter = new DoAfterArgs(EntityManager, args.User, ent.Comp.BatteryRemovalKeyDelay, new CFPowerArmorRemoveBatteryKeyDoAfterEvent(), ent, ent, used)
            {
                BreakOnMove = true,
                BreakOnDamage = true,
            };

            if (_doAfter.TryStartDoAfter(doAfter))
            {
                _popup.PopupEntity("You start removing the battery...", ent, args.User);
                args.Handled = true;
            }
            return;
        }

        // Battery removal with crowbar (slow)
        if (_tool.HasQuality(used, "Prying"))
        {
            if (ent.Comp.BatterySlot.ContainedEntity == null)
            {
                _popup.PopupEntity("There's no battery to remove!", ent, args.User);
                return;
            }

            var doAfter = new DoAfterArgs(EntityManager, args.User, ent.Comp.BatteryRemovalCrowbarDelay, new CFPowerArmorRemoveBatteryCrowbarDoAfterEvent(), ent, ent, used)
            {
                BreakOnMove = true,
                BreakOnDamage = true,
            };

            if (_doAfter.TryStartDoAfter(doAfter))
            {
                _popup.PopupEntity("You start prying out the battery...", ent, args.User);
                args.Handled = true;
            }
            return;
        }

        // Module installation
        if (TryComp<CFPowerArmorModuleComponent>(used, out var module))
        {
            if (ent.Comp.ModuleContainer.ContainedEntities.Count >= ent.Comp.MaxModules)
            {
                _popup.PopupEntity("The Power Armor has no more module slots!", ent, args.User);
                return;
            }

            if (ent.Comp.ModuleWhitelist != null && !_whitelist.IsValid(ent.Comp.ModuleWhitelist, used))
            {
                _popup.PopupEntity("This module is not compatible!", ent, args.User);
                return;
            }

            var doAfter = new DoAfterArgs(EntityManager, args.User, module.InstallDelay, new CFPowerArmorInstallModuleDoAfterEvent(), ent, ent, used)
            {
                BreakOnMove = true,
                BreakOnDamage = true,
            };

            if (_doAfter.TryStartDoAfter(doAfter))
            {
                _popup.PopupEntity("You start installing the module...", ent, args.User);
                args.Handled = true;
            }
            return;
        }
    }

    private void OnInteractHand(Entity<CFPowerArmorComponent> ent, ref InteractHandEvent args)
    {
        if (args.Handled)
            return;

        // If armor is open and empty, allow entry
        if (ent.Comp.IsOpen && !ent.Comp.HasPilot && !ent.Comp.IsBroken)
        {
            // Check whitelist
            if (ent.Comp.PilotWhitelist != null && !_whitelist.IsValid(ent.Comp.PilotWhitelist, args.User))
            {
                _popup.PopupEntity(Loc.GetString("cf-power-armor-cannot-enter"), ent, args.User);
                return;
            }

            // Check if hands are empty
            if (!TryComp<HandsComponent>(args.User, out var hands) || _hands.CountFreeHands((args.User, hands)) < hands.Count)
            {
                _popup.PopupEntity(Loc.GetString("cf-power-armor-entry-hands-full"), ent, args.User);
                return;
            }

            // Check restricted inventory slots
            string[] restrictedSlots = ["back", "belt", "outerClothing", "head"];
            foreach (var slotName in restrictedSlots)
            {
                if (_inventorySystem.TryGetSlotEntity(args.User, slotName, out var slotEntity) && slotEntity != null)
                {
                    var itemName = Name(slotEntity.Value);
                    _popup.PopupEntity(Loc.GetString("cf-power-armor-entry-remove-slot", ("slot", slotName), ("item", itemName)), ent, args.User);
                    return;
                }
            }

            var doAfter = new DoAfterArgs(EntityManager, args.User, ent.Comp.EntryDelay, new CFPowerArmorEntryDoAfterEvent(), ent, ent)
            {
                BreakOnMove = true,
                BreakOnDamage = true,
            };

            if (_doAfter.TryStartDoAfter(doAfter))
            {
                _popup.PopupEntity(Loc.GetString("cf-power-armor-entering"), ent, args.User);
                args.Handled = true;
            }
        }
    }

    private void OnGetAlternativeVerbs(Entity<CFPowerArmorComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract)
            return;

        var user = args.User;

        // Don't allow interactions with broken armor
        if (ent.Comp.IsBroken)
            return;

        // Open armor (if closed and empty)
        if (!ent.Comp.IsOpen && !ent.Comp.HasPilot)
        {
            var openVerb = new AlternativeVerb
            {
                Text = Loc.GetString("cf-power-armor-verb-open"),
                Act = () =>
                {
                    var doAfter = new DoAfterArgs(EntityManager, user, ent.Comp.OpenDelay, new CFPowerArmorOpenDoAfterEvent(), ent, ent)
                    {
                        BreakOnMove = true,
                        BreakOnDamage = true,
                    };

                    if (_doAfter.TryStartDoAfter(doAfter))
                        _popup.PopupEntity(Loc.GetString("cf-power-armor-opening"), ent, user);
                },
                Priority = 1
            };
            args.Verbs.Add(openVerb);
        }

        // Force open armor (if closed and HAS pilot) - takes longer
        if (!ent.Comp.IsOpen && ent.Comp.HasPilot)
        {
            var forceOpenVerb = new AlternativeVerb
            {
                Text = Loc.GetString("cf-power-armor-verb-force-open"),
                Act = () =>
                {
                    var doAfter = new DoAfterArgs(EntityManager, user, ent.Comp.ForceOpenDelay, new CFPowerArmorForceOpenDoAfterEvent(), ent, ent)
                    {
                        BreakOnMove = true,
                        BreakOnDamage = true,
                    };

                    if (_doAfter.TryStartDoAfter(doAfter))
                        _popup.PopupEntity(Loc.GetString("cf-power-armor-force-opening"), ent, user);
                },
                Priority = 1
            };
            args.Verbs.Add(forceOpenVerb);
        }

        // Close armor (if open and empty)
        if (ent.Comp.IsOpen && !ent.Comp.HasPilot)
        {
            var closeVerb = new AlternativeVerb
            {
                Text = Loc.GetString("cf-power-armor-verb-close"),
                Act = () =>
                {
                    ent.Comp.IsOpen = false;
                    Dirty(ent);
                    UpdateAppearance(ent);

                    if (ent.Comp.CloseSound != null)
                        _audio.PlayEntity(ent.Comp.CloseSound, user, ent);

                    _popup.PopupEntity(Loc.GetString("cf-power-armor-closed-verb"), ent, user);
                },
                Priority = 1
            };
            args.Verbs.Add(closeVerb);
        }

        // Extract pilot (if open and HAS pilot)
        if (ent.Comp.IsOpen && ent.Comp.HasPilot)
        {
            var extractVerb = new AlternativeVerb
            {
                Text = Loc.GetString("cf-power-armor-verb-extract"),
                Act = () =>
                {
                    var doAfter = new DoAfterArgs(EntityManager, user, ent.Comp.ExtractPilotDelay, new CFPowerArmorExtractPilotDoAfterEvent(), ent, ent)
                    {
                        BreakOnMove = true,
                        BreakOnDamage = true,
                    };

                    if (_doAfter.TryStartDoAfter(doAfter))
                        _popup.PopupEntity(Loc.GetString("cf-power-armor-extracting"), ent, user);
                },
                Priority = 2
            };
            args.Verbs.Add(extractVerb);

            // Also allow closing even with pilot inside
            var closeVerb = new AlternativeVerb
            {
                Text = Loc.GetString("cf-power-armor-verb-close"),
                Act = () =>
                {
                    ent.Comp.IsOpen = false;
                    Dirty(ent);
                    UpdateAppearance(ent);

                    if (ent.Comp.CloseSound != null)
                        _audio.PlayEntity(ent.Comp.CloseSound, user, ent);

                    _popup.PopupEntity(Loc.GetString("cf-power-armor-closed-verb"), ent, user);
                },
                Priority = 1
            };
            args.Verbs.Add(closeVerb);
        }
    }

    #endregion

    #region DoAfter Handlers

    private void OnOpenDoAfter(Entity<CFPowerArmorComponent> ent, ref CFPowerArmorOpenDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;

        if (ent.Comp.IsOpen || ent.Comp.HasPilot)
            return;

        ent.Comp.IsOpen = true;
        Dirty(ent);
        UpdateAppearance(ent);

        if (ent.Comp.OpenSound != null)
            _audio.PlayEntity(ent.Comp.OpenSound, args.User, ent);

        _popup.PopupEntity(Loc.GetString("cf-power-armor-opened"), ent, args.User);
    }

    /// <summary>
    ///     Force open an occupied armor from outside.
    /// </summary>
    private void OnForceOpenDoAfter(Entity<CFPowerArmorComponent> ent, ref CFPowerArmorForceOpenDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;

        if (ent.Comp.IsOpen)
            return;

        ent.Comp.IsOpen = true;
        Dirty(ent);
        UpdateAppearance(ent);

        if (ent.Comp.OpenSound != null)
            _audio.PlayEntity(ent.Comp.OpenSound, args.User, ent);

        _popup.PopupEntity(Loc.GetString("cf-power-armor-force-opened"), ent, args.User);

        // Also notify the pilot inside
        if (ent.Comp.HasPilot)
            _popup.PopupEntity(Loc.GetString("cf-power-armor-hatch-forced-open"), ent, ent);
    }

    /// <summary>
    ///     Extract pilot from armor (from outside).
    /// </summary>
    private void OnExtractPilotDoAfter(Entity<CFPowerArmorComponent> ent, ref CFPowerArmorExtractPilotDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;

        if (!ent.Comp.IsOpen || !ent.Comp.HasPilot)
            return;

        // Eject the pilot (force = true to bypass hatch check since it's already open)
        EjectPilot(ent, force: true);

        _popup.PopupEntity(Loc.GetString("cf-power-armor-pilot-extracted"), ent, args.User);
    }

    /// <summary>
    ///     Entry logic using mind transfer.
    ///     1. Store pilot's body in container
    ///     2. Transfer mind from pilot to armor
    ///     3. Player now controls the armor directly
    /// </summary>
    private void OnEntryDoAfter(Entity<CFPowerArmorComponent> ent, ref CFPowerArmorEntryDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;

        if (!ent.Comp.IsOpen || ent.Comp.HasPilot || ent.Comp.IsBroken)
            return;

        var pilot = args.User;

        // 1. Get pilot's mind BEFORE storing body
        if (!_mind.TryGetMind(pilot, out var mindId, out var mind))
        {
            _popup.PopupEntity("You have no mind to transfer!", ent, pilot);
            return;
        }

        // 2. Store pilot's body in container (this hides them)
        if (!_container.Insert(pilot, ent.Comp.PilotSlot))
        {
            _popup.PopupEntity("Failed to enter the Power Armor!", ent, pilot);
            return;
        }

        ent.Comp.StoredPilotBody = pilot;
        ent.Comp.OriginalPilotName = mind.CharacterName;

        // 3. Store original armor name and copy pilot's name to armor
        ent.Comp.OriginalArmorName = Name(ent);
        if (mind.CharacterName != null)
            _metaData.SetEntityName(ent, mind.CharacterName);

        // 4. Make armor sentient (required for mind transfer)
        MakeSentientCommand.MakeSentient(ent, EntityManager);

        // 5. Transfer mind from pilot body to armor
        _mind.TransferTo(mindId, ent.Owner, mind: mind);

        // 6. Close hatch
        ent.Comp.IsOpen = false;
        Dirty(ent);
        UpdateAppearance(ent);

        // 6. Grant actions to the armor (which player now controls)
        _actions.AddAction(ent, ref ent.Comp.ActionToggleHatchEntity, ent.Comp.ActionToggleHatch, ent);
        _actions.AddAction(ent, ref ent.Comp.ActionExitEntity, ent.Comp.ActionExit, ent);
        _actions.AddAction(ent, ref ent.Comp.ActionInventoryEntity, ent.Comp.ActionInventory, ent);

        // Play entry sound and popup
        if (ent.Comp.EntrySound != null)
            _audio.PlayEntity(ent.Comp.EntrySound, ent, ent);

        _popup.PopupEntity("You transfer your consciousness into the Power Armor.", ent, ent);
    }

    /// <summary>
    ///     Exit logic - transfer mind back to pilot's body.
    /// </summary>
    private void OnExitDoAfter(Entity<CFPowerArmorComponent> ent, ref CFPowerArmorExitDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;

        EjectPilot(ent, false);
    }

    /// <summary>
    ///     Ejects the pilot from the armor, transferring their mind back to their body.
    /// </summary>
    /// <param name="force">If true, ignores hatch state and forces ejection.</param>
    public void EjectPilot(Entity<CFPowerArmorComponent> ent, bool force)
    {
        if (ent.Comp.StoredPilotBody is not { } pilotBody)
            return;

        // Must open hatch first (unless forced)
        if (!force && !ent.Comp.IsOpen)
        {
            _popup.PopupEntity("You must open the hatch first!", ent, ent);
            return;
        }

        // 1. Get armor's current mind
        if (!_mind.TryGetMind(ent, out var mindId, out var mind))
            return;

        // 2. Remove pilot body from container
        if (!_container.Remove(pilotBody, ent.Comp.PilotSlot, force: force))
            return;

        // 3. Position pilot body next to armor
        _transform.SetCoordinates(pilotBody, Transform(ent).Coordinates);

        // 4. Transfer mind back to pilot body
        _mind.TransferTo(mindId, pilotBody, mind: mind);

        // 5. Remove actions from armor
        _actions.RemoveProvidedActions(ent, ent);

        // 6. Restore original armor name
        if (ent.Comp.OriginalArmorName != null)
            _metaData.SetEntityName(ent, ent.Comp.OriginalArmorName);

        // 7. Clear stored references (but keep hatch open!)
        ent.Comp.StoredPilotBody = null;
        ent.Comp.OriginalPilotName = null;
        ent.Comp.OriginalArmorName = null;
        // Note: IsOpen stays true - armor remains open after exit
        Dirty(ent);

        // 8. Play exit sound and popup
        if (ent.Comp.ExitSound != null)
            _audio.PlayEntity(ent.Comp.ExitSound, pilotBody, pilotBody);

        _popup.PopupEntity("You return to your body.", pilotBody, pilotBody);
    }

    /// <summary>
    ///     Marks the armor as broken (destroyed state).
    ///     Ejects pilot, drops items, and updates appearance.
    /// </summary>
    public void MarkBroken(Entity<CFPowerArmorComponent> ent)
    {
        if (ent.Comp.IsBroken)
            return;

        ent.Comp.IsBroken = true;
        Dirty(ent);

        // Eject pilot if present
        var hadPilot = ent.Comp.HasPilot;
        var pilotBody = ent.Comp.StoredPilotBody;
        EjectPilot(ent, force: true);

        // Drop all items from armor's hands
        if (TryComp<HandsComponent>(ent, out var hands))
        {
            foreach (var hand in hands.Hands.Keys)
            {
                _hands.TryDrop((ent, hands), hand, checkActionBlocker: false);
            }
        }

        // Update appearance to show destroyed state
        UpdateAppearance(ent);

        // Show message to ejected pilot
        if (hadPilot && pilotBody != null)
            _popup.PopupEntity(Loc.GetString("cf-power-armor-destroyed-ejected"), pilotBody.Value, pilotBody.Value);
    }

    private void OnRemoveBatteryKeyDoAfter(Entity<CFPowerArmorComponent> ent, ref CFPowerArmorRemoveBatteryKeyDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;

        if (ent.Comp.BatterySlot.ContainedEntity is { } battery)
        {
            if (_container.Remove(battery, ent.Comp.BatterySlot))
            {
                _hands.TryPickupAnyHand(args.User, battery);
                _popup.PopupEntity("You remove the battery.", ent, args.User);
            }
        }
    }

    private void OnRemoveBatteryCrowbarDoAfter(Entity<CFPowerArmorComponent> ent, ref CFPowerArmorRemoveBatteryCrowbarDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;

        if (ent.Comp.BatterySlot.ContainedEntity is { } battery)
        {
            if (_container.Remove(battery, ent.Comp.BatterySlot))
            {
                _hands.TryPickupAnyHand(args.User, battery);
                _popup.PopupEntity("You pry out the battery.", ent, args.User);
            }
        }
    }

    private void OnInstallModuleDoAfter(Entity<CFPowerArmorComponent> ent, ref CFPowerArmorInstallModuleDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Used == null)
            return;

        args.Handled = true;

        if (ent.Comp.ModuleContainer.ContainedEntities.Count >= ent.Comp.MaxModules)
            return;

        if (_container.Insert(args.Used.Value, ent.Comp.ModuleContainer))
        {
            if (TryComp<CFPowerArmorModuleComponent>(args.Used.Value, out var module))
            {
                module.InstalledIn = ent;
                Dirty(args.Used.Value, module);
            }

            _popup.PopupEntity("You install the module.", ent, args.User);
            UpdateUI(ent);
        }
    }

    #endregion

    #region Action Handlers

    private void OnExitActionServer(Entity<CFPowerArmorComponent> ent, ref CFPowerArmorExitActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;

        // Must open hatch first
        if (!ent.Comp.IsOpen)
        {
            _popup.PopupEntity("You must open the hatch first!", ent, ent);
            return;
        }

        if (!ent.Comp.HasPilot)
            return;

        // Start exit DoAfter - the armor is the performer now (since mind is in armor)
        var doAfter = new DoAfterArgs(EntityManager, ent, ent.Comp.ExitDelay, new CFPowerArmorExitDoAfterEvent(), ent, ent)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
        };

        if (_doAfter.TryStartDoAfter(doAfter))
            _popup.PopupEntity("You start transferring back to your body...", ent, ent);
    }

    private void OnInventoryActionServer(Entity<CFPowerArmorComponent> ent, ref CFPowerArmorInventoryActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;

        // With mind transfer, the armor is the player, so open UI for armor itself
        _ui.TryToggleUi(ent.Owner, CFPowerArmorUiKey.Key, ent);
    }

    #endregion

    #region Battery Management

    protected override void OnBatteryInserted(Entity<CFPowerArmorComponent> ent, EntityUid battery)
    {
        if (!HasComp<BatteryComponent>(battery))
            return;

        UpdateBatteryStats(ent);
    }

    protected override void OnBatteryRemoved(Entity<CFPowerArmorComponent> ent, EntityUid battery)
    {
        if (!HasComp<BatteryComponent>(battery))
            return;

        ent.Comp.Energy = 0;
        ent.Comp.MaxEnergy = 0;
        ent.Comp.LowPowerWarningPlayed = false;
        Dirty(ent);
        _movement.RefreshMovementSpeedModifiers(ent);
        UpdateUI(ent);
    }

    private void UpdateBatteryStats(Entity<CFPowerArmorComponent> ent)
    {
        if (ent.Comp.BatterySlot.ContainedEntity is { } battery &&
            TryComp<BatteryComponent>(battery, out var batteryComp))
        {
            ent.Comp.Energy = batteryComp.CurrentCharge;
            ent.Comp.MaxEnergy = batteryComp.MaxCharge;
            Dirty(ent);
            _movement.RefreshMovementSpeedModifiers(ent);
            UpdateUI(ent);
        }
    }

    #endregion

    #region UI

    private void OnBoundUIOpened(Entity<CFPowerArmorComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateUI(ent);
    }

    private void OnRemoveModuleMessage(Entity<CFPowerArmorComponent> ent, ref CFPowerArmorRemoveModuleMessage args)
    {
        var module = GetEntity(args.Module);

        if (!ent.Comp.ModuleContainer.Contains(module))
            return;

        if (_container.Remove(module, ent.Comp.ModuleContainer))
        {
            if (TryComp<CFPowerArmorModuleComponent>(module, out var moduleComp))
            {
                moduleComp.InstalledIn = null;
                Dirty(module, moduleComp);
            }

            // Drop at armor's feet
            _transform.DropNextTo(module, ent.Owner);
            UpdateUI(ent);
        }
    }

    private void UpdateUI(Entity<CFPowerArmorComponent> ent)
    {
        var modules = new List<NetEntity>();
        foreach (var module in ent.Comp.ModuleContainer.ContainedEntities)
        {
            modules.Add(GetNetEntity(module));
        }

        var state = new CFPowerArmorBoundUiState(
            ent.Comp.Energy,
            ent.Comp.MaxEnergy,
            ent.Comp.ModuleContainer.ContainedEntities.Count,
            ent.Comp.MaxModules,
            modules
        );

        _ui.SetUiState(ent.Owner, CFPowerArmorUiKey.Key, state);
    }

    #endregion

    private const float UiUpdateInterval = 1f; // Update UI once per second
    private float _uiUpdateAccumulator;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // Throttle UI updates to once per second
        _uiUpdateAccumulator += frameTime;
        if (_uiUpdateAccumulator < UiUpdateInterval)
            return;

        _uiUpdateAccumulator -= UiUpdateInterval;

        // Periodically update UI for all power armors with pilots
        var query = EntityQueryEnumerator<CFPowerArmorComponent>();
        while (query.MoveNext(out var uid, out var armor))
        {
            if (!armor.HasPilot)
                continue;

            UpdateUI((uid, armor));
        }
    }
}
