using JetBrains.Annotations;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Forge.Crafting.Requirements;

/// <summary>
/// Base class for crafting requirements. Requirements block crafting if not met.
/// Implement CheckRequirement to validate and PostCraft to consume resources.
/// </summary>
[ImplicitDataDefinitionForInheritors]
[MeansImplicitUse]
public abstract partial class CFCraftRequirement
{
    public abstract bool CheckRequirement(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities);

    public virtual void PostCraft(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
    }

    public virtual string GetRequirementTitle(IPrototypeManager protoManager)
    {
        return string.Empty;
    }

    public virtual EntityPrototype? GetRequirementEntityView(IPrototypeManager protoManager)
    {
        return null;
    }

    public virtual SpriteSpecifier? GetRequirementTexture(IPrototypeManager protoManager)
    {
        return null;
    }

    public virtual Color GetRequirementColor(IPrototypeManager protoManager)
    {
        return Color.White;
    }

    protected virtual int GetAvailableCount(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        return 0;
    }

    public virtual FixedPoint2 GetAvailableAmount(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        HashSet<EntityUid> availableEntities)
    {
        return FixedPoint2.New(GetAvailableCount(entManager, protoManager, availableEntities));
    }

    protected virtual int GetRequiredCount()
    {
        return 1;
    }

    public virtual FixedPoint2 GetRequiredAmount()
    {
        return FixedPoint2.New(GetRequiredCount());
    }

    public virtual bool IsTool => false;
}
