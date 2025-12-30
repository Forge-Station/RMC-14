using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Crafting.Requirements;

/// <summary>
/// Crafting requirement that checks for presence of a tool entity.
/// Tools are NOT consumed during crafting - they act as catalysts.
/// </summary>
[DataDefinition]
public sealed partial class CFToolRequirement : CFCraftRequirement
{
    [DataField(required: true)]
    public EntProtoId ToolProtoId;

    [DataField]
    public bool AllowDerived = true;

    public override bool CheckRequirement(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        foreach (var ent in availableEntities)
        {
            if (!entManager.TryGetComponent<MetaDataComponent>(ent, out var meta))
                continue;

            var entityProtoId = meta.EntityPrototype?.ID;
            if (entityProtoId == null)
                continue;

            if (MatchesProto(protoManager, entityProtoId))
                return true;
        }

        return false;
    }


    public override string GetRequirementTitle(IPrototypeManager protoManager)
    {
        if (!protoManager.TryIndex(ToolProtoId, out var proto))
            return Loc.GetString("cf-requirement-error-tool");

        return $"{proto.Name} ({Loc.GetString("cf-requirement-tool-not-consumed")})";
    }

    public override EntityPrototype? GetRequirementEntityView(IPrototypeManager protoManager)
    {
        if (!protoManager.TryIndex(ToolProtoId, out var proto))
            return null;

        return proto;
    }

    protected override int GetAvailableCount(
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

    protected override int GetRequiredCount()
    {
        return 1;
    }

    public override bool IsTool => true;

    private bool MatchesProto(IPrototypeManager protoManager, string entityProtoId)
    {
        if (entityProtoId == ToolProtoId.Id)
            return true;

        if (!AllowDerived)
            return false;

        return MatchesProtoHierarchy(protoManager, entityProtoId);
    }

    private bool MatchesProtoHierarchy(IPrototypeManager protoManager, string entityProtoId)
    {
        if (entityProtoId == ToolProtoId.Id)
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
}
