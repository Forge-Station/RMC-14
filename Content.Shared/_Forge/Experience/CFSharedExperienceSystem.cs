using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Experience;

/// <summary>
/// Shared base system for experience/leveling functionality.
/// Handles prototype caching and level calculations.
/// </summary>
public abstract class CFSharedExperienceSystem : EntitySystem
{
    [Dependency] protected readonly IPrototypeManager Prototypes = default!;

    /// <summary>
    /// Cached progression prototypes for performance.
    /// </summary>
    private readonly Dictionary<string, CFLevelProgressionPrototype> _progressionCache = new();

    public override void Initialize()
    {
        base.Initialize();

        CacheProgressionPrototypes();
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);
    }

    private void CacheProgressionPrototypes()
    {
        _progressionCache.Clear();
        foreach (var proto in Prototypes.EnumeratePrototypes<CFLevelProgressionPrototype>())
        {
            _progressionCache[proto.ID] = proto;
        }
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<CFLevelProgressionPrototype>())
            CacheProgressionPrototypes();
    }

    /// <summary>
    /// Get cached progression prototype by ID.
    /// </summary>
    public CFLevelProgressionPrototype? GetProgressionPrototype(ProtoId<CFLevelProgressionPrototype> protoId)
    {
        return _progressionCache.GetValueOrDefault(protoId);
    }

    /// <summary>
    /// Get XP required to reach the next level.
    /// </summary>
    public int GetXPForNextLevel(int currentLevel, ProtoId<CFLevelProgressionPrototype> progressionId)
    {
        var proto = GetProgressionPrototype(progressionId);
        if (proto == null)
            return int.MaxValue;

        var nextEntry = proto.GetLevelEntry(currentLevel + 1);
        return nextEntry?.XPRequired ?? int.MaxValue;
    }

    /// <summary>
    /// Get the maximum level from a progression prototype.
    /// </summary>
    public int GetMaxLevel(ProtoId<CFLevelProgressionPrototype> progressionId)
    {
        var proto = GetProgressionPrototype(progressionId);
        return proto?.MaxLevel ?? 0;
    }

    /// <summary>
    /// Check if the entity is at maximum level.
    /// </summary>
    public bool IsMaxLevel(Entity<CFExperienceComponent> ent)
    {
        var maxLevel = GetMaxLevel(ent.Comp.ProgressionId);
        return ent.Comp.Level >= maxLevel;
    }

    /// <summary>
    /// Get skill points awarded for a specific level.
    /// </summary>
    public int GetSkillPointsForLevel(int level, ProtoId<CFLevelProgressionPrototype> progressionId)
    {
        var proto = GetProgressionPrototype(progressionId);
        if (proto == null)
            return 0;

        var entry = proto.GetLevelEntry(level);
        return entry?.SkillPoints ?? 0;
    }

    /// <summary>
    /// Get the current level from a component.
    /// </summary>
    public int GetLevel(EntityUid entity)
    {
        return TryComp<CFExperienceComponent>(entity, out var comp) ? comp.Level : 0;
    }

    /// <summary>
    /// Get available skill points from a component.
    /// </summary>
    public int GetAvailableSkillPoints(EntityUid entity)
    {
        return TryComp<CFExperienceComponent>(entity, out var comp) ? comp.AvailableSkillPoints : 0;
    }
}
