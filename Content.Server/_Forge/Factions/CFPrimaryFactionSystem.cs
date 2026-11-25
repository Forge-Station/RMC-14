using Content.Server.GameTicking.Events;
using Content.Shared._Forge.Factions;
using Content.Shared._Forge.Special;
using Content.Shared._Forge.Special.Modifiers;
using Content.Shared.GameTicking;
using Content.Shared.Mobs;
using Content.Shared.Popups;
using Content.Shared.Roles;
using Robust.Server.GameStates;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Factions;

/// <summary>
///     Server-side PrimaryFaction system.
///     Handles kill tracking, reputation changes, and round lifecycle.
/// </summary>
public sealed class CFPrimaryFactionSystem : CFSharedPrimaryFactionSystem
{
    [Dependency] private readonly PvsOverrideSystem _pvsOverride = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly CFSharedSpecialSystem _special = default!;

    private EntityUid? _globalTrackerEntity;

    public override void Initialize()
    {
        base.Initialize();

        // Round lifecycle
        SubscribeLocalEvent<RoundStartingEvent>(OnRoundStarting);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestartCleanup);

        // Component lifecycle
        SubscribeLocalEvent<CFPrimaryFactionMemberComponent, ComponentStartup>(OnMemberStartup);

        // Player spawn - store job title
        SubscribeLocalEvent<CFPrimaryFactionMemberComponent, PlayerSpawnCompleteEvent>(OnPlayerSpawned);

        // Kill tracking (same pattern as CFExperienceSystem)
        SubscribeLocalEvent<CFPrimaryFactionMemberComponent, MobStateChangedEvent>(OnMobStateChanged);
    }

    #region Round Lifecycle

    private void OnRoundStarting(RoundStartingEvent ev)
    {
        EnsureGlobalTracker();
    }

    private void OnRoundRestartCleanup(RoundRestartCleanupEvent ev)
    {
        var tracker = TryGetGlobalTracker();
        if (tracker != null)
            QueueDel(tracker.Value);

        _globalTrackerEntity = null;
    }

    private Entity<CFGlobalFactionReputationComponent> EnsureGlobalTracker()
    {
        if (_globalTrackerEntity is { } existing &&
            TryComp(existing, out CFGlobalFactionReputationComponent? existingComp))
        {
            return (existing, existingComp);
        }

        var tracker = TryGetGlobalTracker();
        if (tracker != null)
        {
            _globalTrackerEntity = tracker.Value;
            return tracker.Value;
        }

        // Spawn new tracker in Nullspace
        var trackerEntity = Spawn(null, MapCoordinates.Nullspace);
        var comp = EnsureComp<CFGlobalFactionReputationComponent>(trackerEntity);

        // Initialize all faction pairs to 0 (neutral)
        InitializeGlobalReputation(comp);

        _pvsOverride.AddGlobalOverride(trackerEntity);
        Dirty(trackerEntity, comp);

        _globalTrackerEntity = trackerEntity;
        return (trackerEntity, comp);
    }

    private void InitializeGlobalReputation(CFGlobalFactionReputationComponent comp)
    {
        // Initialize all faction pairs to 0 (neutral)
        // Skip self-referential pairs (NCR->NCR doesn't make sense)
        foreach (var faction in GetAllFactions())
        {
            comp.FactionReputation[faction.ID] = new Dictionary<ProtoId<CFPrimaryFactionPrototype>, int>();

            foreach (var otherFaction in GetAllFactions())
            {
                // No self-reputation - a faction doesn't have reputation with itself
                if (faction.ID == otherFaction.ID)
                    continue;

                comp.FactionReputation[faction.ID][otherFaction.ID] = 0;
            }
        }
    }

    #endregion

    #region Member Lifecycle

    private void OnMemberStartup(Entity<CFPrimaryFactionMemberComponent> ent, ref ComponentStartup args)
    {
        // Validate that PrimaryFaction is a valid prototype
        if (GetFactionPrototype(ent.Comp.PrimaryFaction) == null)
        {
            Log.Warning($"Invalid PrimaryFaction '{ent.Comp.PrimaryFaction}' on {ToPrettyString(ent)}");
            return;
        }

        // Fill in missing factions with default 0
        // YAML-specified values in job's special section are preserved
        // Using TryAdd for single dictionary lookup instead of ContainsKey + indexer
        foreach (var faction in GetAllFactions())
        {
            ent.Comp.Reputation.TryAdd(faction.ID, 0);
        }

        // Lock faction membership
        ent.Comp.IsLocked = true;
        Dirty(ent);
    }

    private void OnPlayerSpawned(Entity<CFPrimaryFactionMemberComponent> ent, ref PlayerSpawnCompleteEvent args)
    {
        // Store job title and icon for display in faction terminal
        if (args.JobId == null)
            return;

        if (!Prototypes.TryIndex<JobPrototype>(args.JobId, out var job))
            return;

        ent.Comp.JobTitle = job.LocalizedName;
        ent.Comp.JobIcon = job.Icon;
        Dirty(ent);
    }

    #endregion

    #region Kill Tracking

    private void OnMobStateChanged(Entity<CFPrimaryFactionMemberComponent> victim, ref MobStateChangedEvent args)
    {
        // Only process death
        if (args.NewMobState != MobState.Dead)
            return;

        // Don't process repeated death
        if (args.OldMobState == MobState.Dead)
            return;

        // Is there a killer?
        if (args.Origin is not { } killerUid)
            return;

        // Ignore suicide (self-kill)
        if (killerUid == victim.Owner)
            return;

        // Does killer have faction component?
        if (!TryComp<CFPrimaryFactionMemberComponent>(killerUid, out var killerComp))
            return;

        // Get config
        var config = GetConfigPrototype(killerComp.ConfigId);
        if (config == null)
            return;

        // Calculate base penalties
        var basePenalty = config.FactionKillOverrides.TryGetValue(victim.Comp.PrimaryFaction, out var overridePenalty)
            ? overridePenalty
            : config.KillPersonalPenalty;

        // Apply Charisma modifier to personal penalty
        // CH 1 = 200% penalty, CH 5 = 100%, CH 10 = 50%
        var charisma = _special.GetStat(killerUid, CFSpecialStatType.Charisma);
        var charismaModifier = CFCharismaModifierSystem.GetReputationPenaltyMultiplier(charisma);
        var personalPenalty = (int)Math.Round(basePenalty * charismaModifier);

        // No global penalty for same-faction kills
        var isSameFaction = killerComp.PrimaryFaction == victim.Comp.PrimaryFaction;
        var globalPenalty = isSameFaction ? 0 : config.KillGlobalPenalty;

        // Is killer a player?
        var killerIsPlayer = HasComp<ActorComponent>(killerUid);

        // Raise cancellable event
        var killEvent = new CFPlayerKilledFactionMemberEvent(
            killerUid,
            victim,
            killerComp.PrimaryFaction,
            victim.Comp.PrimaryFaction,
            personalPenalty,
            killerIsPlayer ? globalPenalty : 0);

        RaiseLocalEvent(killerUid, ref killEvent);

        if (killEvent.Cancelled)
            return;

        // Apply personal reputation penalty
        ModifyPersonalReputation(
            (killerUid, killerComp),
            victim.Comp.PrimaryFaction,
            killEvent.PersonalPenalty);

        // Apply global reputation penalty only for player kills
        if (killerIsPlayer && killEvent.GlobalPenalty != 0)
        {
            ModifyGlobalReputation(
                killerComp.PrimaryFaction,
                victim.Comp.PrimaryFaction,
                killEvent.GlobalPenalty);
        }
    }

    #endregion

    #region Reputation Modification

    /// <summary>
    ///     Modifies personal reputation and raises events.
    /// </summary>
    public void ModifyPersonalReputation(
        Entity<CFPrimaryFactionMemberComponent> ent,
        ProtoId<CFPrimaryFactionPrototype> faction,
        int delta)
    {
        if (delta == 0)
            return;

        var config = GetConfigPrototype(ent.Comp.ConfigId);
        var minRep = config?.PersonalRepMin ?? -100;
        var maxRep = config?.PersonalRepMax ?? 100;

        var oldRep = ent.Comp.Reputation.GetValueOrDefault(faction, 0);
        var oldLevel = CFReputationLevelExtensions.GetLevelFromValue(oldRep);

        var newRep = Math.Clamp(oldRep + delta, minRep, maxRep);
        var newLevel = CFReputationLevelExtensions.GetLevelFromValue(newRep);

        if (oldRep == newRep)
            return;

        ent.Comp.Reputation[faction] = newRep;
        Dirty(ent);

        // Raise change event
        var changeEvent = new CFPersonalReputationChangedEvent(
            ent, faction, oldRep, newRep, oldLevel, newLevel);
        RaiseLocalEvent(ent, ref changeEvent);

        // If level changed, raise level change event and show popup
        if (oldLevel != newLevel)
        {
            var levelEvent = new CFReputationLevelChangedEvent(
                ent, faction, oldLevel, newLevel, newLevel > oldLevel);
            RaiseLocalEvent(ent, ref levelEvent);

            // Show popup to player
            ShowReputationLevelPopup(ent, faction, newLevel, newLevel > oldLevel);
        }
    }

    /// <summary>
    ///     Modifies global faction-to-faction reputation.
    ///     Changes are mutual: both source→target and target→source are modified.
    /// </summary>
    public void ModifyGlobalReputation(
        ProtoId<CFPrimaryFactionPrototype> source,
        ProtoId<CFPrimaryFactionPrototype> target,
        int delta)
    {
        if (delta == 0)
            return;

        // Validate both factions exist
        if (GetFactionPrototype(source) == null || GetFactionPrototype(target) == null)
        {
            Log.Warning($"Invalid faction in ModifyGlobalReputation: source='{source}', target='{target}'");
            return;
        }

        // Apply mutual reputation change (both directions)
        ApplyGlobalReputationChange(source, target, delta);
        ApplyGlobalReputationChange(target, source, delta);
    }

    /// <summary>
    ///     Applies a one-directional global reputation change.
    /// </summary>
    private void ApplyGlobalReputationChange(
        ProtoId<CFPrimaryFactionPrototype> from,
        ProtoId<CFPrimaryFactionPrototype> to,
        int delta)
    {
        var tracker = EnsureGlobalTracker();
        var config = GetConfigPrototype(tracker.Comp.ConfigId);
        var minRep = config?.GlobalRepMin ?? -1000;
        var maxRep = config?.GlobalRepMax ?? 1000;

        if (!tracker.Comp.FactionReputation.TryGetValue(from, out var targetReps))
        {
            targetReps = new Dictionary<ProtoId<CFPrimaryFactionPrototype>, int>();
            tracker.Comp.FactionReputation[from] = targetReps;
        }

        var oldRep = targetReps.GetValueOrDefault(to, 0);
        var newRep = Math.Clamp(oldRep + delta, minRep, maxRep);

        if (oldRep == newRep)
            return;

        targetReps[to] = newRep;
        Dirty(tracker);

        // Raise event
        var changeEvent = new CFGlobalReputationChangedEvent(from, to, oldRep, newRep);
        RaiseLocalEvent(ref changeEvent);
    }

    /// <summary>
    ///     Sets personal reputation directly.
    /// </summary>
    public void SetPersonalReputation(
        Entity<CFPrimaryFactionMemberComponent> ent,
        ProtoId<CFPrimaryFactionPrototype> faction,
        int newValue)
    {
        var oldRep = ent.Comp.Reputation.GetValueOrDefault(faction, 0);
        var delta = newValue - oldRep;
        ModifyPersonalReputation(ent, faction, delta);
    }

    /// <summary>
    ///     Sets global reputation directly.
    /// </summary>
    public void SetGlobalReputation(
        ProtoId<CFPrimaryFactionPrototype> source,
        ProtoId<CFPrimaryFactionPrototype> target,
        int newValue)
    {
        var oldRep = GetGlobalReputation(source, target);
        var delta = newValue - oldRep;
        ModifyGlobalReputation(source, target, delta);
    }

    #endregion

    #region Popups

    private void ShowReputationLevelPopup(
        EntityUid entity,
        ProtoId<CFPrimaryFactionPrototype> faction,
        CFReputationLevel newLevel,
        bool isImprovement)
    {
        var factionProto = GetFactionPrototype(faction);
        if (factionProto == null)
            return;

        var factionName = Loc.GetString(factionProto.Name);
        var levelName = Loc.GetString(newLevel.GetLocKey());

        var message = isImprovement
            ? Loc.GetString("cf-reputation-level-increased",
                ("faction", factionName), ("level", levelName))
            : Loc.GetString("cf-reputation-level-decreased",
                ("faction", factionName), ("level", levelName));

        var popupType = isImprovement ? PopupType.Medium : PopupType.MediumCaution;
        _popup.PopupEntity(message, entity, entity, popupType);
    }

    #endregion
}
