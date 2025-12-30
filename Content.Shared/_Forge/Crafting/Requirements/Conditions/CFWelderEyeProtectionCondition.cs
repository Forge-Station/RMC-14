using Content.Shared.Eye.Blinding.Components;
using Content.Shared.Eye.Blinding.Systems;
using Content.Shared.Popups;
using Content.Shared.StatusEffectNew;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Crafting.Requirements;

/// <summary>
/// Applies temporary blindness if the user crafts without eye protection.
/// </summary>
[DataDefinition]
public sealed partial class CFWelderEyeProtectionCondition : CFCraftCondition
{
    public override CFCraftConditionPhases Phases => CFCraftConditionPhases.Start;

    /// <summary>
    /// Duration of temporary blindness applied when unprotected.
    /// Matches the default welder harm window.
    /// </summary>
    [DataField]
    public TimeSpan StatusEffectTime = TimeSpan.FromSeconds(10);

    [DataField]
    public EntProtoId StatusEffectProto = "CFStatusEffectTemporaryBlindness";

    public override bool CheckCondition(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        EntityUid workbench,
        EntityUid user)
    {
        return GetProtection(entManager, user) >= StatusEffectTime;
    }

    public override void FailedEffect(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        EntityUid workbench,
        EntityUid user)
    {
        var missingProtection = StatusEffectTime - GetProtection(entManager, user);
        if (missingProtection <= TimeSpan.Zero)
            return;

        if (!entManager.TryGetComponent(user, out BlindableComponent? _))
            return;

        var durationSeconds = (float) missingProtection.TotalSeconds;
        var statusEffects = entManager.System<SharedStatusEffectsSystem>();
        statusEffects.TryAddStatusEffectDuration(
            user,
            StatusEffectProto,
            TimeSpan.FromSeconds(durationSeconds));

        entManager.System<SharedPopupSystem>()
            .PopupEntity(Loc.GetString("cf-condition-welder-eye-protection-popup"), user, PopupType.MediumCaution);
    }

    public override string GetConditionTitle(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        EntityUid workbench,
        EntityUid user)
    {
        return Loc.GetString("cf-condition-welder-eye-protection-title");
    }

    public override string GetConditionDescription(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        EntityUid workbench,
        EntityUid user)
    {
        return Loc.GetString("cf-condition-welder-eye-protection-description");
    }

    private TimeSpan GetProtection(IEntityManager entManager, EntityUid user)
    {
        var ev = new GetEyeProtectionEvent();
        entManager.EventBus.RaiseLocalEvent(user, ev);
        return ev.Protection;
    }
}
