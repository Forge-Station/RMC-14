using Content.Shared._Forge.Special;
using Content.Shared._Forge.Special.Modifiers;
using Content.Shared.Throwing;

namespace Content.Server._Forge.Special.Modifiers;

/// <summary>
///     Server-side Strength modifier system.
///     Handles BeforeThrowEvent which is server-only (HandsSystem.TryThrow).
///     All other Strength modifiers (melee damage, thrown damage, embed extraction)
///     are handled by the shared base class via broadcast events.
/// </summary>
public sealed class CFStrengthModifierSystem : Shared._Forge.Special.Modifiers.CFStrengthModifierSystem
{
    public override void Initialize()
    {
        base.Initialize();

        // BeforeThrowEvent is raised on the PLAYER entity (which has CFSpecialComponent)
        // Server-only because HandsSystem.TryThrow is server-only
        SubscribeLocalEvent<CFSpecialComponent, BeforeThrowEvent>(OnBeforeThrow);
    }

    /// <summary>
    ///     Modifies throw speed based on Strength stat.
    ///     Uses the same multiplier as weapon damage (50% to 150%).
    /// </summary>
    private void OnBeforeThrow(Entity<CFSpecialComponent> ent, ref BeforeThrowEvent args)
    {
        var strength = Special.GetStat(ent.Owner, CFSpecialStatType.Strength);
        var multiplier = GetWeaponMultiplier(strength);

        args.ThrowSpeed *= multiplier;
    }
}
