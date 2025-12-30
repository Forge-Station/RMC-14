using JetBrains.Annotations;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Forge.Crafting.Requirements;

/// <summary>
/// When a crafting condition should be evaluated.
/// </summary>
[Flags]
public enum CFCraftConditionPhases : byte
{
    None = 0,
    Start = 1 << 0,
    Finish = 1 << 1
}

/// <summary>
/// Base class for crafting conditions. Conditions don't block crafting but may cause
/// negative effects if not met.
/// </summary>
[ImplicitDataDefinitionForInheritors]
[MeansImplicitUse]
public abstract partial class CFCraftCondition
{
    public virtual CFCraftConditionPhases Phases => CFCraftConditionPhases.Finish;

    public abstract bool CheckCondition(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        EntityUid workbench,
        EntityUid user);

    public virtual void PostCraft(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        EntityUid workbench,
        EntityUid user)
    {
    }

    public abstract void FailedEffect(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        EntityUid workbench,
        EntityUid user);

    public virtual string GetConditionTitle(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        EntityUid workbench,
        EntityUid user)
    {
        return string.Empty;
    }

    public virtual string GetConditionDescription(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        EntityUid workbench,
        EntityUid user)
    {
        return string.Empty;
    }

    public virtual SpriteSpecifier? GetConditionTexture(IPrototypeManager protoManager)
    {
        return null;
    }
}
