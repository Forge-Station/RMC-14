using Content.Server.Administration.Logs;
using Content.Server.Movement.Systems;
using Content.Server._Forge.Experience;
using Content.Server._Forge.Special.Modifiers;
using Content.Server._Forge.Squads;
using Content.Shared._Forge.Experience;
using Content.Shared._Forge.Factions;
using Content.Shared._Forge.PowerArmor;
using Content.Shared._Forge.Special;
using Content.Shared._Forge.Squads;
using Content.Shared._RMC14.Evasion;
using Content.Shared.Actions;
using Content.Shared.Administration.Logs;
using Content.Shared.Database;
using Content.Shared.Humanoid;
using Content.Shared.IdentityManagement;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Robust.Shared.Containers;

namespace Content.Server._Forge.Special;

/// <summary>
///     Server-side system for S.P.E.C.I.A.L. character stats.
///     Handles MapInit, BUI events, validation, and logging.
/// </summary>
public sealed class CFSpecialSystem : CFSharedSpecialSystem
{
    [Dependency] private readonly SharedActionsSystem _actions = default!;
    [Dependency] private readonly IAdminLogManager _adminLog = default!;
    [Dependency] private readonly SharedContainerSystem _container = default!;
    [Dependency] private readonly CFEnduranceModifierSystem _endurance = default!;
    [Dependency] private readonly EvasionSystem _evasion = default!;
    [Dependency] private readonly CFExperienceSystem _experience = default!;
    [Dependency] private readonly ContentEyeSystem _eye = default!;
    [Dependency] private readonly CFSharedPrimaryFactionSystem _factions = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly MovementSpeedModifierSystem _movementSpeed = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly CFSquadSystem _squad = default!;
    [Dependency] private readonly SharedUserInterfaceSystem _ui = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CFSpecialComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<CFSpecialComponent, ComponentRemove>(OnRemove);

        // Subscribe to squad UI update events (raised by CFSquadSystem after squad mutations)
        SubscribeLocalEvent<CFSpecialComponent, CFSquadUIUpdateNeededEvent>(OnSquadUIUpdate);

        Subs.BuiEvents<CFSpecialComponent>(CFSpecialUiKey.Key,
            subs =>
            {
                subs.Event<BoundUIOpenedEvent>(OnBUIOpened);
                subs.Event<CFSpecialStatChangeBuiMsg>(OnStatChange);
                subs.Event<CFSpecialConfirmBuiMsg>(OnConfirm);
                // Squad events (from Squad tab in SPECIAL window)
                subs.Event<CFSquadRenameMessage>(OnSquadRename);
                subs.Event<CFSquadSetCallsignMessage>(OnSquadSetCallsign);
                subs.Event<CFSquadKickMessage>(OnSquadKick);
                subs.Event<CFSquadLeaveMessage>(OnSquadLeave);
                subs.Event<CFSquadDisbandMessage>(OnSquadDisband);
            });
    }

    private void OnMapInit(Entity<CFSpecialComponent> ent, ref MapInitEvent args)
    {
        // Add action to player
        _actions.AddAction(ent, ref ent.Comp.Action, ent.Comp.ActionId);
        Dirty(ent);

        // FORGE: Initialize PVS and Zoom based on Perception stat
        // IMPORTANT: ResetZoom first (it resets PvsScale to 1), then UpdatePvsScale
        _eye.ResetZoom(ent.Owner);
        _eye.UpdatePvsScale(ent.Owner);

        // FORGE: Initialize HP thresholds and blood volume based on Endurance stat
        _endurance.UpdateEnduranceModifiers(ent.Owner);

        // FORGE: Initialize movement speed based on Agility stat
        _movementSpeed.RefreshMovementSpeedModifiers(ent.Owner);

        // FORGE: Initialize evasion modifiers based on Agility and Luck stats
        _evasion.RefreshEvasionModifiers(ent.Owner);
    }

    private void OnRemove(Entity<CFSpecialComponent> ent, ref ComponentRemove args)
    {
        // Remove action when component is removed
        _actions.RemoveAction(ent.Owner, ent.Comp.Action);
    }

    private void OnBUIOpened(Entity<CFSpecialComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateUIState(ent, args.Actor);
    }

    private void OnStatChange(Entity<CFSpecialComponent> ent, ref CFSpecialStatChangeBuiMsg args)
    {
        // Cannot change if already finalized
        if (ent.Comp.IsFinalized)
            return;

        // Only allow +1 or -1 changes (prevent cheating)
        var delta = Math.Clamp(args.Delta, -1, 1);
        if (delta == 0)
            return;

        // Get current value
        if (!ent.Comp.Stats.TryGetValue(args.Stat, out var currentValue))
            return;

        var newValue = currentValue + delta;

        // Validate range
        if (newValue < ent.Comp.MinStatValue || newValue > ent.Comp.MaxStatValue)
            return;

        // Check total points constraint (only when adding points)
        if (delta > 0)
        {
            var currentTotal = 0;
            foreach (var v in ent.Comp.Stats.Values)
                currentTotal += v;

            if (currentTotal >= ent.Comp.TotalPoints)
                return; // No more points to allocate
        }

        // Apply change
        ent.Comp.Stats[args.Stat] = newValue;
        Dirty(ent);

        // FORGE: If Perception changed, update PVS and Zoom immediately
        // IMPORTANT: ResetZoom first (it resets PvsScale to 1), then UpdatePvsScale
        // Use GetVisualEntity to apply to Power Armor if pilot is inside
        if (args.Stat == CFSpecialStatType.Perception)
        {
            var visualEntity = GetVisualEntity(ent.Owner);
            _eye.ResetZoom(visualEntity);
            _eye.UpdatePvsScale(visualEntity);
        }

        // FORGE: If Endurance changed, update HP thresholds and blood volume
        if (args.Stat == CFSpecialStatType.Endurance)
        {
            _endurance.UpdateEnduranceModifiers(ent.Owner);
        }

        // FORGE: If Agility changed, refresh movement speed modifiers and evasion
        if (args.Stat == CFSpecialStatType.Agility)
        {
            _movementSpeed.RefreshMovementSpeedModifiers(ent.Owner);
            _evasion.RefreshEvasionModifiers(ent.Owner);
        }

        // FORGE: If Luck changed, refresh evasion modifiers
        if (args.Stat == CFSpecialStatType.Luck)
        {
            _evasion.RefreshEvasionModifiers(ent.Owner);
        }

        // Update UI
        UpdateUIState(ent, args.Actor);
    }

    private void OnConfirm(Entity<CFSpecialComponent> ent, ref CFSpecialConfirmBuiMsg args)
    {
        // Cannot confirm if already finalized
        if (ent.Comp.IsFinalized)
        {
            _popup.PopupEntity(Loc.GetString("cf-special-already-finalized"), ent, args.Actor);
            return;
        }

        // Server-side validation
        if (!ValidateStatValues(args.Stats, ent.Comp.MinStatValue, ent.Comp.MaxStatValue,
                ent.Comp.TotalPoints, out var error))
        {
            // Log to admin - this is suspicious
            var playerName = Identity.Name(args.Actor, EntityManager);
            _adminLog.Add(LogType.Action, LogImpact.High,
                $"SPECIAL validation failed for {ToPrettyString(args.Actor)} ({playerName}): {error}. " +
                $"Values: S={args.Stats.GetValueOrDefault(CFSpecialStatType.Strength)} " +
                $"P={args.Stats.GetValueOrDefault(CFSpecialStatType.Perception)} " +
                $"E={args.Stats.GetValueOrDefault(CFSpecialStatType.Endurance)} " +
                $"C={args.Stats.GetValueOrDefault(CFSpecialStatType.Charisma)} " +
                $"I={args.Stats.GetValueOrDefault(CFSpecialStatType.Intelligence)} " +
                $"A={args.Stats.GetValueOrDefault(CFSpecialStatType.Agility)} " +
                $"L={args.Stats.GetValueOrDefault(CFSpecialStatType.Luck)}");

            _popup.PopupEntity(Loc.GetString("cf-special-validation-failed"), ent, args.Actor);
            return;
        }

        // Apply final values
        foreach (var (stat, value) in args.Stats)
        {
            ent.Comp.Stats[stat] = value;
        }

        ent.Comp.IsFinalized = true;
        Dirty(ent);

        // FORGE: Update PVS and Zoom based on final Perception value
        // IMPORTANT: ResetZoom first (it resets PvsScale to 1), then UpdatePvsScale
        // Use GetVisualEntity to apply to Power Armor if pilot is inside
        var visualEntity = GetVisualEntity(ent.Owner);
        _eye.ResetZoom(visualEntity);
        _eye.UpdatePvsScale(visualEntity);

        // FORGE: Update HP thresholds and blood volume based on final Endurance value
        _endurance.UpdateEnduranceModifiers(ent.Owner);

        // FORGE: Update movement speed based on final Agility value
        _movementSpeed.RefreshMovementSpeedModifiers(ent.Owner);

        // FORGE: Update evasion modifiers based on final Agility and Luck values
        _evasion.RefreshEvasionModifiers(ent.Owner);

        // Update UI to show finalized state
        UpdateUIState(ent, args.Actor);

        // Show success popup
        _popup.PopupEntity(Loc.GetString("cf-special-finalized"), ent, args.Actor);

        // Log successful finalization
        var finalPlayerName = Identity.Name(args.Actor, EntityManager);
        _adminLog.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(args.Actor)} ({finalPlayerName}) finalized SPECIAL stats: " +
            $"S={args.Stats.GetValueOrDefault(CFSpecialStatType.Strength)} " +
            $"P={args.Stats.GetValueOrDefault(CFSpecialStatType.Perception)} " +
            $"E={args.Stats.GetValueOrDefault(CFSpecialStatType.Endurance)} " +
            $"C={args.Stats.GetValueOrDefault(CFSpecialStatType.Charisma)} " +
            $"I={args.Stats.GetValueOrDefault(CFSpecialStatType.Intelligence)} " +
            $"A={args.Stats.GetValueOrDefault(CFSpecialStatType.Agility)} " +
            $"L={args.Stats.GetValueOrDefault(CFSpecialStatType.Luck)}");
    }

    /// <summary>
    ///     Called when CFSquadSystem notifies that squad state has changed.
    ///     Updates the SPECIAL window UI to reflect the new squad state.
    /// </summary>
    private void OnSquadUIUpdate(Entity<CFSpecialComponent> ent, ref CFSquadUIUpdateNeededEvent args)
    {
        // Update the SPECIAL UI state for this entity
        UpdateUIState(ent, ent.Owner);
    }

    private void UpdateUIState(Entity<CFSpecialComponent> ent, EntityUid actor)
    {
        // Get character info for header
        var characterName = Identity.Name(ent, EntityManager);
        var age = 0;
        var gender = "Unknown";
        var race = "Human";

        if (TryComp<HumanoidAppearanceComponent>(ent, out var humanoid))
        {
            age = humanoid.Age;
            gender = humanoid.Sex.ToString();
            race = humanoid.Species.Id;
        }

        // Get XP data (starting level = 0)
        var currentXP = 0;
        var xpForNextLevel = 100;
        var level = 0;
        var availableSkillPoints = 0;
        var isMaxLevel = false;
        var totalKills = 0;

        if (TryComp<CFExperienceComponent>(ent, out var xpComp))
        {
            currentXP = xpComp.CurrentXP;
            level = xpComp.Level;
            availableSkillPoints = xpComp.AvailableSkillPoints;
            isMaxLevel = _experience.IsMaxLevel((ent, xpComp));
            totalKills = xpComp.TotalKills;

            if (!isMaxLevel)
            {
                xpForNextLevel = _experience.GetXPForNextLevel(level, xpComp.ProgressionId);
            }
        }

        // Get faction reputation data
        var factions = new List<CFReputationDisplayData>();
        if (TryComp<CFPrimaryFactionMemberComponent>(ent, out var factionComp))
        {
            foreach (var (factionId, repValue) in factionComp.Reputation)
            {
                var proto = _factions.GetFactionPrototype(factionId);
                if (proto == null)
                    continue;

                factions.Add(new CFReputationDisplayData(
                    factionId,
                    Loc.GetString(proto.Name),
                    repValue,
                    CFReputationLevelExtensions.GetLevelFromValue(repValue)));
            }
        }

        // Get squad data
        var inSquad = false;
        var isSquadLeader = false;
        var squadName = string.Empty;
        var squadMemberCount = 0;
        var squadMaxMembers = 10;
        var squadMembers = new List<CFSquadMemberData>();
        string? squadFaction = null;
        var squadUsedPoints = 0;
        var squadMaxPoints = 0;

        if (TryComp<CFSquadMemberComponent>(ent, out var squadMemberComp))
        {
            inSquad = true;
            var squadEntity = squadMemberComp.Squad;

            if (TryComp<CFSquadTeamComponent>(squadEntity, out var teamComp))
            {
                isSquadLeader = teamComp.Leader == ent.Owner;
                squadName = teamComp.Name;
                squadMemberCount = teamComp.Members.Count;
                squadMaxMembers = teamComp.MaxMembers;

                // Build member list (leader first, then alphabetical)
                if (teamComp.Leader.Valid)
                {
                    squadMembers.Add(CreateSquadMemberData(teamComp.Leader, teamComp));
                }

                var others = new List<CFSquadMemberData>();
                foreach (var member in teamComp.Members)
                {
                    if (member == teamComp.Leader)
                        continue;
                    others.Add(CreateSquadMemberData(member, teamComp));
                }

                others.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.Ordinal));
                squadMembers.AddRange(others);

                // Get faction name from squad
                if (teamComp.Faction != null)
                {
                    var factionProto = _factions.GetFactionPrototype(teamComp.Faction.Value);
                    if (factionProto != null)
                        squadFaction = Loc.GetString(factionProto.Name);
                }

                // Get squad points
                squadUsedPoints = teamComp.UsedSquadPoints;
                squadMaxPoints = teamComp.MaxSquadPoints;
            }
        }

        var state = new CFSpecialBuiState(
            new Dictionary<CFSpecialStatType, int>(ent.Comp.Stats),
            ent.Comp.IsFinalized,
            ent.Comp.TotalPoints,
            ent.Comp.MinStatValue,
            ent.Comp.MaxStatValue,
            characterName,
            age,
            gender,
            race,
            currentXP,
            xpForNextLevel,
            level,
            availableSkillPoints,
            isMaxLevel,
            totalKills,
            factions,
            // Squad fields
            inSquad,
            isSquadLeader,
            squadName,
            squadMemberCount,
            squadMaxMembers,
            squadMembers,
            squadFaction,
            squadUsedPoints,
            squadMaxPoints);

        _ui.SetUiState(ent.Owner, CFSpecialUiKey.Key, state);
    }

    private CFSquadMemberData CreateSquadMemberData(EntityUid uid, CFSquadTeamComponent teamComp)
    {
        // Get job icon and title from PrimaryFaction component
        TryComp<CFPrimaryFactionMemberComponent>(uid, out var factionMember);

        return new CFSquadMemberData
        {
            EntityNetId = GetNetEntity(uid),
            Name = Identity.Name(uid, EntityManager),
            Callsign = teamComp.Callsigns.GetValueOrDefault(uid),
            IsLeader = teamComp.Leader == uid,
            IsAlive = _mobState.IsAlive(uid),
            JobIcon = factionMember?.JobIcon,
            JobTitle = factionMember?.JobTitle
        };
    }

    #region Squad BUI Handlers

    private void OnSquadRename(Entity<CFSpecialComponent> ent, ref CFSquadRenameMessage args)
    {
        _squad.HandleRename(ent.Owner, args.NewName);
    }

    private void OnSquadSetCallsign(Entity<CFSpecialComponent> ent, ref CFSquadSetCallsignMessage args)
    {
        var target = GetEntity(args.Target);
        _squad.HandleSetCallsign(ent.Owner, target, args.Callsign);
    }

    private void OnSquadKick(Entity<CFSpecialComponent> ent, ref CFSquadKickMessage args)
    {
        var target = GetEntity(args.Target);
        _squad.HandleKick(ent.Owner, target);
    }

    private void OnSquadLeave(Entity<CFSpecialComponent> ent, ref CFSquadLeaveMessage args)
    {
        _squad.HandleLeave(ent.Owner);
    }

    private void OnSquadDisband(Entity<CFSpecialComponent> ent, ref CFSquadDisbandMessage args)
    {
        _squad.HandleDisband(ent.Owner);
    }

    #endregion

    #region Helpers

    /// <summary>
    ///     Gets the entity that should receive visual updates (zoom, PVS).
    ///     If the entity is stored inside Power Armor, returns the armor.
    ///     Otherwise returns the entity itself.
    /// </summary>
    /// <remarks>
    ///     When a pilot is inside Power Armor, their body is in a container.
    ///     Visual changes (zoom, PVS) must be applied to the armor (player's current body),
    ///     not to the pilot body (which is hidden in a container).
    /// </remarks>
    private EntityUid GetVisualEntity(EntityUid entity)
    {
        // Check if entity is inside a container
        if (!_container.TryGetContainingContainer((entity, null), out var container))
            return entity;

        // Check if the container owner is Power Armor
        if (TryComp<CFPowerArmorComponent>(container.Owner, out var armor) &&
            armor.StoredPilotBody == entity)
        {
            return container.Owner; // Return armor entity
        }

        return entity;
    }

    #endregion
}
