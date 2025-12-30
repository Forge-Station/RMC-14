using Robust.Shared.Prototypes;
using Content.Shared.Tag;

namespace Content.Shared._Forge.Crafting.Requirements;

/// <summary>
/// Crafting requirement that checks for presence of an entity with a specific tag.
/// Tags are more reliable than prototype hierarchy because they work with abstract parents.
/// Tools are NOT consumed during crafting.
/// </summary>
[DataDefinition]
public sealed partial class CFTagRequirement : CFCraftRequirement
{
    [DataField(required: true)]
    public ProtoId<TagPrototype> Tag;

    [DataField(required: true)]
    public EntProtoId IconPrototype;

    public override bool CheckRequirement(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        var tagSystem = entManager.System<TagSystem>();

        foreach (var ent in availableEntities)
        {
            if (tagSystem.HasTag(ent, Tag))
                return true;
        }

        return false;
    }

    public override string GetRequirementTitle(IPrototypeManager protoManager)
    {
        if (!protoManager.TryIndex(IconPrototype, out var proto))
            return $"{Tag.Id} ({Loc.GetString("cf-requirement-tool-not-consumed")})";

        return $"{proto.Name} ({Loc.GetString("cf-requirement-tool-not-consumed")})";
    }

    public override EntityPrototype? GetRequirementEntityView(IPrototypeManager protoManager)
    {
        if (!protoManager.TryIndex(IconPrototype, out var proto))
            return null;

        return proto;
    }

    protected override int GetAvailableCount(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        var tagSystem = entManager.System<TagSystem>();
        var count = 0;

        foreach (var ent in availableEntities)
        {
            if (tagSystem.HasTag(ent, Tag))
                count++;
        }

        return count;
    }

    protected override int GetRequiredCount()
    {
        return 1;
    }

    public override bool IsTool => true;
}
