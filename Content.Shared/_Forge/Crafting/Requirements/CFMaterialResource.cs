using Content.Shared.Materials;
using Content.Shared.Stacks;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Forge.Crafting.Requirements;

/// <summary>
/// Crafting requirement that consumes materials based on PhysicalComposition.
/// Accounts for stack counts when calculating available material.
/// </summary>
[DataDefinition]
public sealed partial class CFMaterialResource : CFCraftRequirement
{
    [DataField(required: true)]
    public ProtoId<MaterialPrototype> Material;

    [DataField]
    public int Amount = 1;

    public override bool CheckRequirement(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        var totalAmount = GetTotalMaterialAmount(entManager, availableEntities);
        return totalAmount >= Amount;
    }

    public override void PostCraft(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        var stackSystem = entManager.System<SharedStackSystem>();
        var remainingAmount = Amount;

        foreach (var ent in availableEntities)
        {
            if (remainingAmount <= 0)
                break;

            if (!entManager.TryGetComponent<PhysicalCompositionComponent>(ent, out var composition))
                continue;

            if (!composition.MaterialComposition.TryGetValue(Material.Id, out var materialPerUnit))
                continue;

            var stackCount = 1;

            if (entManager.TryGetComponent(ent, out StackComponent? stack))
                stackCount = stack.Count;

            var totalMaterialInEntity = materialPerUnit * stackCount;

            if (totalMaterialInEntity <= remainingAmount)
            {
                if (stack != null)
                    stackSystem.Use(ent, stackCount, stack);
                else
                    entManager.QueueDeleteEntity(ent);

                remainingAmount -= totalMaterialInEntity;
            }
            else
            {
                var itemsToRemove = (int)Math.Ceiling((double)remainingAmount / materialPerUnit);

                if (stack != null)
                {
                    stackSystem.Use(ent, itemsToRemove, stack);
                }
                else
                {
                    entManager.QueueDeleteEntity(ent);
                }

                remainingAmount = 0;
            }
        }
    }

    public override string GetRequirementTitle(IPrototypeManager protoManager)
    {
        if (!protoManager.TryIndex(Material, out var materialProto))
            return Loc.GetString("cf-requirement-error-material");

        return $"{Loc.GetString(materialProto.Name)} x{Amount}";
    }

    public override SpriteSpecifier? GetRequirementTexture(IPrototypeManager protoManager)
    {
        if (!protoManager.TryIndex(Material, out var materialProto))
            return null;

        return materialProto.Icon;
    }

    protected override int GetAvailableCount(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        return GetTotalMaterialAmount(entManager, availableEntities);
    }

    protected override int GetRequiredCount()
    {
        return Amount;
    }

    private int GetTotalMaterialAmount(
        IEntityManager entManager,
        HashSet<EntityUid> availableEntities)
    {
        var totalAmount = 0;

        foreach (var ent in availableEntities)
        {
            if (!entManager.TryGetComponent<PhysicalCompositionComponent>(ent, out var composition))
                continue;

            if (!composition.MaterialComposition.TryGetValue(Material.Id, out var materialPerUnit))
                continue;

            var stackCount = 1;
            if (entManager.TryGetComponent<StackComponent>(ent, out var stack))
                stackCount = stack.Count;

            totalAmount += materialPerUnit * stackCount;
        }

        return totalAmount;
    }
}
