using Content.Shared.Stacks;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Forge.Crafting.Requirements;

/// <summary>
/// Crafting requirement that consumes items from a specific stack type.
/// Uses SharedStackSystem for proper stack manipulation.
/// </summary>
[DataDefinition]
public sealed partial class CFStackResource : CFCraftRequirement
{
    [DataField(required: true)]
    public ProtoId<StackPrototype> Stack;

    [DataField]
    public int Count = 1;

    public override bool CheckRequirement(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        var totalCount = 0;

        foreach (var ent in availableEntities)
        {
            if (!entManager.TryGetComponent<StackComponent>(ent, out var stack))
                continue;

            if (stack.StackTypeId != Stack)
                continue;

            totalCount += stack.Count;
        }

        return totalCount >= Count;
    }

    public override void PostCraft(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        var stackSystem = entManager.System<SharedStackSystem>();
        var remainingCount = Count;

        foreach (var ent in availableEntities)
        {
            if (remainingCount <= 0)
                break;

            if (!entManager.TryGetComponent<StackComponent>(ent, out var stack))
                continue;

            if (stack.StackTypeId != Stack)
                continue;

            var toConsume = Math.Min(remainingCount, stack.Count);

            if (!stackSystem.Use(ent, toConsume, stack))
                continue;

            remainingCount -= toConsume;
        }
    }

    public override string GetRequirementTitle(IPrototypeManager protoManager)
    {
        if (!protoManager.TryIndex(Stack, out var stackProto))
            return Loc.GetString("cf-requirement-error-stack");

        return $"{Loc.GetString(stackProto.Name)} x{Count}";
    }

    public override SpriteSpecifier? GetRequirementTexture(IPrototypeManager protoManager)
    {
        if (!protoManager.TryIndex(Stack, out var stackProto))
            return null;

        return stackProto.Icon;
    }

    protected override int GetAvailableCount(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        var totalCount = 0;

        foreach (var ent in availableEntities)
        {
            if (!entManager.TryGetComponent<StackComponent>(ent, out var stack))
                continue;

            if (stack.StackTypeId != Stack)
                continue;

            totalCount += stack.Count;
        }

        return totalCount;
    }

    protected override int GetRequiredCount()
    {
        return Count;
    }
}
