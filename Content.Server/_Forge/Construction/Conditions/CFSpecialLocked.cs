using Content.Shared._Forge.Storage;
using Content.Shared.Construction;
using Content.Shared.Examine;
using JetBrains.Annotations;

namespace Content.Server._Forge.Construction.Conditions;

/// <summary>
///     Construction graph condition that checks if a CFSpecialLock is locked.
///     Used to prevent deconstruction of locked SPECIAL crates.
/// </summary>
[UsedImplicitly]
[DataDefinition]
public sealed partial class CFSpecialLocked : IGraphCondition
{
    [DataField("locked")]
    public bool IsLocked { get; private set; } = true;

    public bool Condition(EntityUid uid, IEntityManager entityManager)
    {
        if (!entityManager.TryGetComponent(uid, out CFSpecialLockComponent? lockComp))
            return true;

        return lockComp.IsLocked == IsLocked;
    }

    public bool DoExamine(ExaminedEvent args)
    {
        var entMan = IoCManager.Resolve<IEntityManager>();
        var entity = args.Examined;

        if (!entMan.TryGetComponent(entity, out CFSpecialLockComponent? lockComp))
            return true;

        switch (IsLocked)
        {
            case true when !lockComp.IsLocked:
                args.PushMarkup(Loc.GetString("construction-examine-condition-lock"));
                return true;
            case false when lockComp.IsLocked:
                args.PushMarkup(Loc.GetString("construction-examine-condition-unlock"));
                return true;
        }

        return false;
    }

    public IEnumerable<ConstructionGuideEntry> GenerateGuideEntry()
    {
        yield return new ConstructionGuideEntry()
        {
            Localization = IsLocked
                ? "construction-step-condition-wire-panel-lock"
                : "construction-step-condition-wire-panel-unlock"
        };
    }
}
