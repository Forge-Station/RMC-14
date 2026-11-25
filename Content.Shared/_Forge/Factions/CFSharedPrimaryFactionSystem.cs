using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Factions;

/// <summary>
///     Shared base system for PrimaryFaction reputation.
///     Provides read-only API for faction and reputation data.
/// </summary>
/// <remarks>
///     This system only contains read-only methods.
///     All mutations are handled by the Server system.
/// </remarks>
public abstract class CFSharedPrimaryFactionSystem : EntitySystem
{
    [Dependency] protected readonly IPrototypeManager Prototypes = default!;

    // Empty dictionary for GetAllReputations to avoid allocations
    private static readonly IReadOnlyDictionary<ProtoId<CFPrimaryFactionPrototype>, int> EmptyReputations =
        new Dictionary<ProtoId<CFPrimaryFactionPrototype>, int>();

    #region Public Read API

    /// <summary>
    ///     Gets entity's primary faction.
    /// </summary>
    public ProtoId<CFPrimaryFactionPrototype>? GetPrimaryFaction(EntityUid entity)
    {
        if (!TryComp<CFPrimaryFactionMemberComponent>(entity, out var comp))
            return null;
        return comp.PrimaryFaction;
    }

    /// <summary>
    ///     Gets entity's personal reputation with a faction.
    /// </summary>
    public int GetPersonalReputation(EntityUid entity, ProtoId<CFPrimaryFactionPrototype> faction)
    {
        if (!TryComp<CFPrimaryFactionMemberComponent>(entity, out var comp))
            return 0;
        return comp.Reputation.GetValueOrDefault(faction, 0);
    }

    /// <summary>
    ///     Gets entity's reputation level with a faction.
    /// </summary>
    public CFReputationLevel GetReputationLevel(EntityUid entity, ProtoId<CFPrimaryFactionPrototype> faction)
    {
        var rep = GetPersonalReputation(entity, faction);
        return CFReputationLevelExtensions.GetLevelFromValue(rep);
    }

    /// <summary>
    ///     Gets all personal reputations for an entity.
    ///     Returns read-only view to avoid allocations.
    /// </summary>
    public IReadOnlyDictionary<ProtoId<CFPrimaryFactionPrototype>, int> GetAllReputations(EntityUid entity)
    {
        if (!TryComp<CFPrimaryFactionMemberComponent>(entity, out var comp))
            return EmptyReputations;
        return comp.Reputation;
    }

    /// <summary>
    ///     Checks if entity belongs to a specific faction.
    /// </summary>
    public bool IsMemberOf(EntityUid entity, ProtoId<CFPrimaryFactionPrototype> faction)
    {
        var primary = GetPrimaryFaction(entity);
        return primary != null && primary == faction;
    }

    /// <summary>
    ///     Gets faction prototype by ID.
    /// </summary>
    public CFPrimaryFactionPrototype? GetFactionPrototype(ProtoId<CFPrimaryFactionPrototype> id)
    {
        return Prototypes.TryIndex(id, out CFPrimaryFactionPrototype? proto) ? proto : null;
    }

    /// <summary>
    ///     Gets config prototype by ID.
    /// </summary>
    public CFReputationConfigPrototype? GetConfigPrototype(ProtoId<CFReputationConfigPrototype> id)
    {
        return Prototypes.TryIndex(id, out CFReputationConfigPrototype? proto) ? proto : null;
    }

    /// <summary>
    ///     Gets all registered faction prototypes.
    /// </summary>
    public IEnumerable<CFPrimaryFactionPrototype> GetAllFactions()
    {
        return Prototypes.EnumeratePrototypes<CFPrimaryFactionPrototype>();
    }

    /// <summary>
    ///     Gets the number of registered factions.
    /// </summary>
    public int GetFactionCount()
    {
        return Prototypes.Count<CFPrimaryFactionPrototype>();
    }

    #endregion

    #region Global Reputation API

    /// <summary>
    ///     Gets global reputation between two factions.
    /// </summary>
    public int GetGlobalReputation(
        ProtoId<CFPrimaryFactionPrototype> source,
        ProtoId<CFPrimaryFactionPrototype> target)
    {
        var tracker = TryGetGlobalTracker();
        if (tracker == null)
            return 0;

        if (!tracker.Value.Comp.FactionReputation.TryGetValue(source, out var targetReps))
            return 0;

        return targetReps.GetValueOrDefault(target, 0);
    }

    /// <summary>
    ///     Tries to get the global reputation tracker entity.
    /// </summary>
    protected Entity<CFGlobalFactionReputationComponent>? TryGetGlobalTracker()
    {
        var query = EntityQueryEnumerator<CFGlobalFactionReputationComponent>();
        if (!query.MoveNext(out var entity, out var comp))
            return null;

        return (entity, comp);
    }

    #endregion
}
