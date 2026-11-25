using Content.Server.EUI;
using Content.Shared._Forge.Factions;
using Content.Shared._Forge.Special;
using Content.Shared._Forge.Special.Modifiers;
using Content.Shared._Forge.Squads;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Timing;
using Robust.Shared.Utility;
using MobStateValue = Content.Shared.Mobs.MobState;

namespace Content.Server._Forge.Squads;

public sealed class CFSquadSystem : CFSharedSquadSystem
{
    [Dependency] private readonly EuiManager _eui = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly CFSharedPrimaryFactionSystem _faction = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly CFSharedSpecialSystem _special = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GetVerbsEvent<Verb>>(OnGetVerbs);

        SubscribeLocalEvent<CFSquadMemberComponent, MobStateChangedEvent>(OnMemberMobStateChanged);
        SubscribeLocalEvent<CFSquadMemberComponent, PlayerDetachedEvent>(OnMemberDetached);
    }

    private void OnMemberMobStateChanged(EntityUid uid, CFSquadMemberComponent component, MobStateChangedEvent args)
    {
        // If leader dies, disband squad
        if (args.NewMobState == MobStateValue.Dead && IsSquadLeader(uid))
        {
            if (GetSquad(uid) is { } squad)
            {
                DisbandSquad(squad, CFSquadDisbandReason.LeaderDeath);
            }
        }
    }

    private void OnMemberDetached(EntityUid uid, CFSquadMemberComponent component, PlayerDetachedEvent args)
    {
        // If leader disconnects (detaches from entity), disband squad
        if (IsSquadLeader(uid))
        {
            if (GetSquad(uid) is { } squad)
            {
                DisbandSquad(squad, CFSquadDisbandReason.LeaderDisconnect);
            }
        }
    }

    /// <summary>
    ///     Notifies systems that squad state has changed and UI needs updating.
    ///     Called after any squad mutation (rename, kick, join, leave, etc.).
    /// </summary>
    private void UpdateSquadUi(EntityUid squad, CFSquadTeamComponent? teamComp = null)
    {
        if (!Resolve(squad, ref teamComp))
            return;

        // Notify systems (like CFSpecialSystem) that squad UI needs updating
        RaiseSquadUIUpdateEvent(squad, teamComp);
    }

    /// <summary>
    ///     Raises CFSquadUIUpdateNeededEvent on all squad members so other systems
    ///     (like CFSpecialSystem) can update their UIs.
    /// </summary>
    private void RaiseSquadUIUpdateEvent(EntityUid squad, CFSquadTeamComponent? teamComp = null)
    {
        if (!Resolve(squad, ref teamComp))
            return;

        var ev = new CFSquadUIUpdateNeededEvent(squad);
        foreach (var member in teamComp.Members)
        {
            RaiseLocalEvent(member, ref ev);
        }
    }

    private CFSquadMemberData CreateMemberData(EntityUid uid, CFSquadTeamComponent teamComp)
    {
        return new CFSquadMemberData
        {
            EntityNetId = GetNetEntity(uid),
            Name = GetEntityName(uid),
            Callsign = teamComp.Callsigns.GetValueOrDefault(uid),
            IsLeader = teamComp.Leader == uid,
            IsAlive = _mobState.IsAlive(uid)
        };
    }

    private void OnGetVerbs(GetVerbsEvent<Verb> args)
    {
        if (!args.CanInteract || !args.CanAccess)
            return;

        // Squad Invite Verb
        // Target must be a player
        if (!HasComp<ActorComponent>(args.Target))
            return;

        // Validation using shared logic
        if (!CanInvite(args.User, args.Target, out var reason))
        {
            // If specific reason provided and meaningful to show disabled verb?
            // Usually we just don't show the verb if invalid, or show it disabled with reason.
            // Requirement: "If inviter is regular member: verb hidden/blocked."
            // Requirement: "Max squad size... verb blocked/hidden."
            
            // If failure is "already in squad" or "different faction", maybe hide.
            // If failure is "squad full", show disabled?
            // For simplicity and to match "hidden/blocked", I'll add it as disabled if it's a valid target type but failed checks,
            // or just hide it. The shared CanInvite covers all cases. 
            // I'll hide it if completely impossible (e.g. self, or regular member), disable if temporary (pending).
            
            // However, CanInvite returns a reason string.
            // If I am a member but not leader, CanInvite returns false.
            return;
        }

        var verb = new Verb
        {
            Text = Loc.GetString("cf-squad-verb-invite"),
            Icon = new SpriteSpecifier.Texture(new ResPath("/Textures/Interface/VerbIcons/group.svg.192dpi.png")),
            Act = () => InvitePlayer(args.User, args.Target)
        };

        args.Verbs.Add(verb);
    }

    public void InvitePlayer(EntityUid inviter, EntityUid target)
    {
        if (!CanInvite(inviter, target, out var reason))
        {
            _popup.PopupEntity(Loc.GetString(reason ?? "cf-squad-error-generic"), inviter, inviter);
            return;
        }

        // Determine squad context
        EntityUid? squad = null;
        if (TryComp<CFSquadMemberComponent>(inviter, out var memberComp))
        {
            squad = memberComp.Squad;
        }

        // Create EUI
        if (!TryComp<ActorComponent>(target, out var targetActor))
            return;

        var inviterName = GetEntityName(inviter);
        var squadName = squad != null ? GetSquadName(squad.Value) ?? "Squad" : GenerateDefaultSquadName(inviter);

        var eui = new CFSquadInviteEui(target, inviter, squad, this, inviterName, squadName);
        _eui.OpenEui(eui, targetActor.PlayerSession);

        // Add pending component
        var inviteComp = EnsureComp<CFSquadInviteComponent>(target);
        inviteComp.Inviter = inviter;
        inviteComp.Squad = squad;

        // Setup timeout
        Timer.Spawn(TimeSpan.FromSeconds(InviteTimeoutSeconds), () =>
        {
            if (!Exists(target) || !HasComp<CFSquadInviteComponent>(target))
                return;
            
            // Close EUI if still open (this is tricky without ref, but EuiManager handles closing if we instruct it? 
            // Actually CFSquadInviteEui handles its own lifetime via standard EUI flow, 
            // but we need to remove the component.
            // The EUI doesn't automatically close on timeout unless we tell it.
            // Since we didn't store the EUI ref in component, we can't easily close it from here.
            // However, removing the component invalidates the state.
            // We'll just remove the component. The user can still click accept/deny but we'll validate again.
            // Actually, best practice: Close the EUI.
            // We can iterate EUIs for the player or just let the validation fail on Accept.
            // For now, we clear the component.
            RemComp<CFSquadInviteComponent>(target);
            _popup.PopupEntity(Loc.GetString("cf-squad-invite-timeout"), target, target);
        });
    }

    public void AcceptInvite(EntityUid inviter, EntityUid target, EntityUid? existingSquad)
    {
        // Re-validate
        if (!CanInvite(inviter, target, out var reason))
        {
            _popup.PopupEntity(Loc.GetString(reason ?? "cf-squad-error-generic"), target, target);
            return;
        }

        if (existingSquad != null)
        {
            // Join existing
            if (!Exists(existingSquad.Value))
                return;
                
            AddMember(existingSquad.Value, target);
        }
        else
        {
            // Create new
            CreateSquad(inviter, target);
        }
    }

    public void ClearPendingInvite(EntityUid target)
    {
        RemComp<CFSquadInviteComponent>(target);
    }

    private void CreateSquad(EntityUid leader, EntityUid firstMember)
    {
        // Create squad entity dynamically (no prototype needed)
        var squad = Spawn(null, MapCoordinates.Nullspace);
        var squadComp = EnsureComp<CFSquadTeamComponent>(squad);

        squadComp.Leader = leader;
        squadComp.Name = GenerateDefaultSquadName(leader);
        squadComp.Faction = _faction.GetPrimaryFaction(leader);

        // Calculate squad capacity from leader's Charisma (Command stat)
        var leaderCharisma = _special.GetStat(leader, CFSpecialStatType.Charisma);
        squadComp.MaxSquadPoints = CFCharismaModifierSystem.GetCommandPoints(leaderCharisma);

        // Initialize used points with leader's Cohesion cost
        var leaderCohesion = CFCharismaModifierSystem.GetCohesionCost(leaderCharisma);
        squadComp.UsedSquadPoints = leaderCohesion;

        // Raise created event
        var ev = new CFSquadCreatedEvent(squad, leader, squadComp.Faction);
        RaiseLocalEvent(squad, ref ev, true);

        // Add leader as member first (cost already counted above)
        AddMember(squad, leader, true);

        // Add first member (will add their Cohesion cost)
        AddMember(squad, firstMember, false);
    }

    private void AddMember(EntityUid squad, EntityUid member, bool isLeader = false)
    {
        if (!TryComp<CFSquadTeamComponent>(squad, out var teamComp))
            return;

        // Add member's Cohesion cost (for non-leader - leader's cost is added in CreateSquad)
        if (!isLeader)
        {
            var memberCharisma = _special.GetStat(member, CFSpecialStatType.Charisma);
            var cohesionCost = CFCharismaModifierSystem.GetCohesionCost(memberCharisma);
            teamComp.UsedSquadPoints += cohesionCost;
        }

        teamComp.Members.Add(member);
        Dirty(squad, teamComp);

        var memberComp = EnsureComp<CFSquadMemberComponent>(member);
        memberComp.Squad = squad;
        Dirty(member, memberComp);

        if (isLeader)
        {
            EnsureComp<CFSquadLeaderComponent>(member).Squad = squad;
        }

        // Event
        var ev = new CFSquadMemberJoinedEvent(squad, member);
        RaiseLocalEvent(squad, ref ev, true);

        UpdateSquadUi(squad, teamComp);
    }

    private void RemoveMember(EntityUid squad, EntityUid member, bool kicked, EntityUid? kicker)
    {
        if (!TryComp<CFSquadTeamComponent>(squad, out var teamComp))
            return;

        if (!teamComp.Members.Remove(member))
            return;

        // Refund member's Cohesion cost
        var memberCharisma = _special.GetStat(member, CFSpecialStatType.Charisma);
        var cohesionCost = CFCharismaModifierSystem.GetCohesionCost(memberCharisma);
        teamComp.UsedSquadPoints -= cohesionCost;

        // Cleanup components
        RemComp<CFSquadMemberComponent>(member);
        RemComp<CFSquadLeaderComponent>(member); // Just in case

        // Clear callsign
        teamComp.Callsigns.Remove(member);

        Dirty(squad, teamComp);

        // Events
        if (kicked)
        {
            var ev = new CFSquadMemberKickedEvent(squad, member, kicker ?? EntityUid.Invalid);
            RaiseLocalEvent(squad, ref ev, true);

            // Popup for kicked
            var squadName = teamComp.Name;
            _popup.PopupEntity(Loc.GetString("cf-squad-kicked-popup", ("squad", squadName)), member, member, PopupType.LargeCaution);
        }
        else
        {
            var ev = new CFSquadMemberLeftEvent(squad, member);
            RaiseLocalEvent(squad, ref ev, true);
        }

        // Notify the removed member's SPECIAL UI to update (will show "not in squad")
        var uiEv = new CFSquadUIUpdateNeededEvent(squad);
        RaiseLocalEvent(member, ref uiEv);

        // Check for disband conditions
        // 1. Leader left? (Should be handled by specific Disband call, but if RemoveMember called on leader...)
        if (member == teamComp.Leader)
        {
            DisbandSquad(squad, CFSquadDisbandReason.ManualDisband); // Or some other reason?
            return;
        }

        // 2. Only one member remaining?
        if (teamComp.Members.Count <= 1)
        {
            DisbandSquad(squad, CFSquadDisbandReason.OnlyOneRemaining);
            return;
        }

        UpdateSquadUi(squad, teamComp);
    }

    private void DisbandSquad(EntityUid squad, CFSquadDisbandReason reason)
    {
        if (!TryComp<CFSquadTeamComponent>(squad, out var teamComp))
            return;

        // Store members list before modifying (we'll notify them after component removal)
        var membersToNotify = new List<EntityUid>(teamComp.Members);

        // First: show popups and remove components
        foreach (var member in membersToNotify)
        {
            if (member != teamComp.Leader || (reason != CFSquadDisbandReason.LeaderDeath && reason != CFSquadDisbandReason.LeaderDisconnect))
            {
                _popup.PopupEntity(Loc.GetString("cf-squad-disbanded-popup", ("squad", teamComp.Name)), member, member, PopupType.LargeCaution);
            }

            RemComp<CFSquadMemberComponent>(member);
            RemComp<CFSquadLeaderComponent>(member);
        }

        // Second: notify SPECIAL UI AFTER components removed (so UI shows "not in squad")
        foreach (var member in membersToNotify)
        {
            var uiEv = new CFSquadUIUpdateNeededEvent(squad);
            RaiseLocalEvent(member, ref uiEv);
        }

        // Event
        var ev = new CFSquadDisbandedEvent(squad, teamComp.Leader, reason);
        RaiseLocalEvent(squad, ref ev, true);

        QueueDel(squad);
    }

    #region Public Handle Methods (called from CFSpecialSystem BUI handlers)

    /// <summary>
    ///     Handles squad rename request. Only leader can rename.
    /// </summary>
    public void HandleRename(EntityUid uid, string newName)
    {
        if (!TryComp<CFSquadMemberComponent>(uid, out var memberComp))
            return;

        var squad = memberComp.Squad;
        if (!TryComp<CFSquadTeamComponent>(squad, out var teamComp))
            return;

        // Only leader can rename
        if (uid != teamComp.Leader)
            return;

        if (!IsValidSquadName(newName, out _))
            return;

        var oldName = teamComp.Name;
        teamComp.Name = newName;
        Dirty(squad, teamComp);

        var ev = new CFSquadRenamedEvent(squad, oldName, newName, uid);
        RaiseLocalEvent(squad, ref ev, true);

        UpdateSquadUi(squad, teamComp);
    }

    /// <summary>
    ///     Handles callsign change request. Only leader can set callsigns.
    /// </summary>
    public void HandleSetCallsign(EntityUid uid, EntityUid target, string callsign)
    {
        if (!TryComp<CFSquadMemberComponent>(uid, out var memberComp))
            return;

        var squad = memberComp.Squad;
        if (!TryComp<CFSquadTeamComponent>(squad, out var teamComp))
            return;

        // Only leader can set callsigns
        if (uid != teamComp.Leader)
            return;

        if (!IsValidCallsign(callsign, out _))
            return;

        if (!teamComp.Members.Contains(target))
            return;

        var oldCallsign = teamComp.Callsigns.GetValueOrDefault(target);

        if (string.IsNullOrEmpty(callsign))
            teamComp.Callsigns.Remove(target);
        else
            teamComp.Callsigns[target] = callsign;

        Dirty(squad, teamComp);

        var ev = new CFSquadCallsignChangedEvent(squad, target, oldCallsign, callsign, uid);
        RaiseLocalEvent(squad, ref ev, true);

        UpdateSquadUi(squad, teamComp);
    }

    /// <summary>
    ///     Handles kick request. Only leader can kick.
    /// </summary>
    public void HandleKick(EntityUid uid, EntityUid target)
    {
        if (!TryComp<CFSquadMemberComponent>(uid, out var memberComp))
            return;

        var squad = memberComp.Squad;
        if (!TryComp<CFSquadTeamComponent>(squad, out var teamComp))
            return;

        // Only leader can kick
        if (uid != teamComp.Leader)
            return;

        if (target == uid) return; // Cannot kick self
        if (!teamComp.Members.Contains(target)) return;

        RemoveMember(squad, target, true, uid);
    }

    /// <summary>
    ///     Handles leave request. Leader cannot leave (must disband).
    /// </summary>
    public void HandleLeave(EntityUid uid)
    {
        if (!TryComp<CFSquadMemberComponent>(uid, out var memberComp))
            return;

        var squad = memberComp.Squad;
        if (!TryComp<CFSquadTeamComponent>(squad, out var teamComp))
            return;

        // Leader cannot leave (must disband instead)
        if (uid == teamComp.Leader)
            return;

        if (!teamComp.Members.Contains(uid))
            return;

        RemoveMember(squad, uid, false, null);
    }

    /// <summary>
    ///     Handles disband request. Only leader can disband.
    /// </summary>
    public void HandleDisband(EntityUid uid)
    {
        if (!TryComp<CFSquadMemberComponent>(uid, out var memberComp))
            return;

        var squad = memberComp.Squad;
        if (!TryComp<CFSquadTeamComponent>(squad, out var teamComp))
            return;

        // Only leader can disband
        if (uid != teamComp.Leader)
            return;

        DisbandSquad(squad, CFSquadDisbandReason.ManualDisband);
    }

    #endregion

    #region Validation Overrides

    /// <inheritdoc />
    public override bool CanBeInSameSquad(EntityUid entity1, EntityUid entity2)
    {
        var faction1 = _faction.GetPrimaryFaction(entity1);
        var faction2 = _faction.GetPrimaryFaction(entity2);

        // Both must have a faction
        if (faction1 == null || faction2 == null)
            return false;

        return faction1 == faction2;
    }

    /// <inheritdoc />
    public override bool CanInvite(EntityUid inviter, EntityUid target, out string? reason)
    {
        reason = null;

        // Can't invite yourself
        if (inviter == target)
        {
            reason = "cf-squad-error-self-invite";
            return false;
        }

        // Target must have a faction
        var targetFaction = _faction.GetPrimaryFaction(target);
        if (targetFaction == null)
        {
            reason = "cf-squad-error-no-faction";
            return false;
        }

        // Inviter must have a faction
        var inviterFaction = _faction.GetPrimaryFaction(inviter);
        if (inviterFaction == null)
        {
            reason = "cf-squad-error-no-faction";
            return false;
        }

        // Must be same faction
        if (targetFaction != inviterFaction)
        {
            reason = "cf-squad-error-different-faction";
            return false;
        }

        // Target must not already be in a squad
        if (IsInSquad(target))
        {
            reason = "cf-squad-error-already-in-squad";
            return false;
        }

        // Target must not have a pending invite
        if (HasComp<CFSquadInviteComponent>(target))
        {
            reason = "cf-squad-error-pending-invite";
            return false;
        }

        // If inviter is a regular member (not leader), they can't invite
        if (IsInSquad(inviter) && !IsSquadLeader(inviter))
        {
            reason = "cf-squad-error-not-leader";
            return false;
        }

        // Calculate target's Cohesion cost
        var targetCharisma = _special.GetStat(target, CFSpecialStatType.Charisma);
        var targetCohesion = CFCharismaModifierSystem.GetCohesionCost(targetCharisma);

        var inviterSquad = GetSquad(inviter);
        if (inviterSquad != null)
        {
            // Existing squad - check if target can fit
            if (!TryComp<CFSquadTeamComponent>(inviterSquad.Value, out var squadComp))
            {
                reason = "cf-squad-error-generic";
                return false;
            }

            var remainingPoints = squadComp.MaxSquadPoints - squadComp.UsedSquadPoints;
            if (targetCohesion > remainingPoints)
            {
                reason = "cf-squad-error-insufficient-cohesion";
                return false;
            }
        }
        else
        {
            // Creating new squad - check if leader can afford both (self + target)
            var inviterCharisma = _special.GetStat(inviter, CFSpecialStatType.Charisma);
            var maxPoints = CFCharismaModifierSystem.GetCommandPoints(inviterCharisma);
            var leaderCost = CFCharismaModifierSystem.GetCohesionCost(inviterCharisma);

            if (leaderCost + targetCohesion > maxPoints)
            {
                reason = "cf-squad-error-insufficient-command";
                return false;
            }
        }

        // Target must be alive
        if (!_mobState.IsAlive(target))
        {
            reason = "cf-squad-error-target-not-alive";
            return false;
        }

        return true;
    }

    #endregion
}
