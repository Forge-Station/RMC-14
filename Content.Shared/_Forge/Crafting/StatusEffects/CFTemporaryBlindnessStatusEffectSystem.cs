using Content.Shared.Eye.Blinding.Components;
using Content.Shared.StatusEffectNew;

namespace Content.Shared._Forge.Crafting.StatusEffects;

/// <summary>
/// Bridges the new status effect system to the existing temporary blindness component on the target.
/// </summary>
public sealed class CFTemporaryBlindnessStatusEffectSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CFTemporaryBlindnessStatusEffectComponent, StatusEffectAppliedEvent>(OnApplied);
        SubscribeLocalEvent<CFTemporaryBlindnessStatusEffectComponent, StatusEffectRemovedEvent>(OnRemoved);
    }

    private void OnApplied(Entity<CFTemporaryBlindnessStatusEffectComponent> ent, ref StatusEffectAppliedEvent args)
    {
        var target = args.Target;
        if (Deleted(target))
            return;

        var marker = EnsureComp<CFTemporaryBlindnessMarkerComponent>(target);
        if (marker.Count == 0)
            marker.HadBlindnessBefore = HasComp<TemporaryBlindnessComponent>(target);
        marker.Count++;
        Dirty(target, marker);

        EnsureComp<TemporaryBlindnessComponent>(target);
    }

    private void OnRemoved(Entity<CFTemporaryBlindnessStatusEffectComponent> ent, ref StatusEffectRemovedEvent args)
    {
        var target = args.Target;
        if (Deleted(target))
            return;

        if (!TryComp(target, out CFTemporaryBlindnessMarkerComponent? marker))
            return;

        marker.Count = Math.Max(0, marker.Count - 1);

        if (marker.Count > 0)
        {
            Dirty(target, marker);
            return;
        }

        RemComp<CFTemporaryBlindnessMarkerComponent>(target);

        if (marker.HadBlindnessBefore)
            return;

        RemComp<TemporaryBlindnessComponent>(target);
    }
}
