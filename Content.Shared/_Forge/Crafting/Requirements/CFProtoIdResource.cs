using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Crafting.Requirements;

/// <summary>
/// Crafting requirement that consumes specific entity prototypes.
/// Matches entities by prototype ID. Optionally can accept derived prototypes via parent chain.
/// </summary>
[DataDefinition]
public sealed partial class CFProtoIdResource : CFCraftRequirement
{
    [DataField(required: true)]
    public EntProtoId ProtoId;

    [DataField]
    public int Count = 1;

    [DataField]
    public bool AllowDerived;

    public override bool CheckRequirement(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        var count = CountMatchingEntities(entManager, protoManager, availableEntities);
        return count >= Count;
    }

    public override void PostCraft(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        var remainingCount = Count;

        foreach (var ent in availableEntities)
        {
            if (!entManager.TryGetComponent<MetaDataComponent>(ent, out var meta))
                continue;

            var entityProtoId = meta.EntityPrototype?.ID;
            if (entityProtoId == null)
                continue;

            if (!MatchesProto(protoManager, entityProtoId))
                continue;

            entManager.QueueDeleteEntity(ent);
            remainingCount--;

            if (remainingCount <= 0)
                break;
        }
    }

    public override string GetRequirementTitle(IPrototypeManager protoManager)
    {
        if (!protoManager.TryIndex(ProtoId, out var proto))
            return Loc.GetString("cf-requirement-error-entity");

        return $"{proto.Name} x{Count}";
    }

    public override EntityPrototype? GetRequirementEntityView(IPrototypeManager protoManager)
    {
        if (!protoManager.TryIndex(ProtoId, out var proto))
            return null;

        return proto;
    }

    protected override int GetAvailableCount(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        return CountMatchingEntities(entManager, protoManager, availableEntities);
    }

    protected override int GetRequiredCount()
    {
        return Count;
    }

    private bool MatchesProto(IPrototypeManager protoManager, string entityProtoId)
    {
        if (entityProtoId == ProtoId.Id)
            return true;

        if (!AllowDerived)
            return false;

        return MatchesProtoHierarchy(protoManager, entityProtoId);
    }

    private bool MatchesProtoHierarchy(IPrototypeManager protoManager, string entityProtoId)
    {
        if (entityProtoId == ProtoId.Id)
            return true;

        if (!protoManager.TryIndex<EntityPrototype>(entityProtoId, out var proto))
            return false;

        if (proto.Parents == null)
            return false;

        foreach (var parentId in proto.Parents)
        {
            if (MatchesProtoHierarchy(protoManager, parentId))
                return true;
        }

        return false;
    }

    private int CountMatchingEntities(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        var count = 0;

        foreach (var ent in availableEntities)
        {
            if (!entManager.TryGetComponent<MetaDataComponent>(ent, out var meta))
                continue;

            var entityProtoId = meta.EntityPrototype?.ID;
            if (entityProtoId == null)
                continue;

            if (MatchesProto(protoManager, entityProtoId))
                count++;
        }

        return count;
    }
}
