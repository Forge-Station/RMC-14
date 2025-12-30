using Content.Shared._RMC14.Chemistry.Reagent;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.Components.SolutionManager;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Forge.Crafting.Requirements;

/// <summary>
/// Crafting requirement that consumes reagents from solution containers.
/// Uses SharedSolutionContainerSystem for proper solution manipulation.
/// </summary>
[DataDefinition]
public sealed partial class CFSolutionResource : CFCraftRequirement
{
    [DataField(required: true)]
    public ProtoId<ReagentPrototype> Reagent;

    [DataField]
    public FixedPoint2 Amount = 1;

    [DataField]
    public float Purity;

    [DataField]
    public EntProtoId? DummyEntityIcon;

    public override bool CheckRequirement(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        var totalAmount = GetTotalReagentAmount(entManager, availableEntities);
        return totalAmount >= Amount;
    }

    public override void PostCraft(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        var solutionSystem = entManager.System<SharedSolutionContainerSystem>();
        var remaining = Amount;

        foreach (var ent in availableEntities)
        {
            if (remaining <= FixedPoint2.Zero)
                break;

            if (!entManager.TryGetComponent<SolutionContainerManagerComponent>(ent, out var manager))
                continue;

            foreach (var (_, soln) in solutionSystem.EnumerateSolutions((ent, manager)))
            {
                if (Purity > 0 && !MeetsPurity(soln.Comp.Solution))
                    continue;

                if (remaining <= FixedPoint2.Zero)
                    break;

                var solution = soln.Comp.Solution;
                var available = solution.GetTotalPrototypeQuantity(Reagent.Id);

                if (available <= FixedPoint2.Zero)
                    continue;

                var toRemove = FixedPoint2.Min(available, remaining);
                solutionSystem.RemoveReagent(soln, Reagent.Id, toRemove);
                remaining -= toRemove;
            }
        }
    }

    public override string GetRequirementTitle(IPrototypeManager protoManager)
    {
        var reagentName = Loc.GetString("cf-requirement-error-reagent");
        var entManager = IoCManager.Resolve<IEntityManager>();

        if (entManager.TrySystem<RMCReagentSystem>(out var reagentSystem) &&
            reagentSystem.TryIndex(Reagent, out var reagent))
        {
            reagentName = reagent.LocalizedName;
        }

        var purityText = Purity > 0 ? $" ({Purity * 100:F0}%)" : string.Empty;
        return $"{reagentName} {Amount}u{purityText}";
    }

    public override EntityPrototype? GetRequirementEntityView(IPrototypeManager protoManager)
    {
        if (DummyEntityIcon != null && protoManager.TryIndex(DummyEntityIcon.Value, out var proto))
            return proto;

        return null;
    }

    public override SpriteSpecifier? GetRequirementTexture(IPrototypeManager protoManager)
    {
        return null;
    }

    protected override int GetAvailableCount(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        var total = GetTotalReagentAmount(entManager, availableEntities);
        if (total >= Amount)
            return GetRequiredCount();

        return (int) Math.Floor(total.Double());
    }

    protected override int GetRequiredCount()
    {
        return (int) Math.Ceiling(Amount.Double());
    }

    public override FixedPoint2 GetAvailableAmount(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        return GetTotalReagentAmount(entManager, availableEntities);
    }

    public override FixedPoint2 GetRequiredAmount()
    {
        return Amount;
    }

    private FixedPoint2 GetTotalReagentAmount(
        IEntityManager entManager,
        HashSet<EntityUid> availableEntities)
    {
        var totalAmount = FixedPoint2.Zero;
        var solutionSystem = entManager.System<SharedSolutionContainerSystem>();

        foreach (var ent in availableEntities)
        {
            if (!entManager.TryGetComponent<SolutionContainerManagerComponent>(ent, out var manager))
                continue;

            foreach (var (_, soln) in solutionSystem.EnumerateSolutions((ent, manager)))
            {
                if (Purity > 0 && !MeetsPurity(soln.Comp.Solution))
                    continue;

                var solution = soln.Comp.Solution;
                totalAmount += solution.GetTotalPrototypeQuantity(Reagent.Id);
            }
        }

        return totalAmount;
    }

    private bool MeetsPurity(Solution solution)
    {
        if (Purity <= 0)
            return true;

        var totalVolume = solution.Volume.Float();

        if (totalVolume <= 0)
            return false;

        var reagentVolume = solution.GetTotalPrototypeQuantity(Reagent.Id).Float();
        var concentration = reagentVolume / totalVolume;

        return concentration >= Purity;
    }
}
