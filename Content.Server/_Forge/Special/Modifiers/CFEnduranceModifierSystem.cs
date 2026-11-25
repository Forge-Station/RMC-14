using Content.Server._Forge.Mobs;
using Content.Shared._Forge.Special;
using Content.Shared.Atmos;
using Content.Shared.Body.Events;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Explosion;
using Content.Shared.FixedPoint;

namespace Content.Server._Forge.Special.Modifiers;

/// <summary>
///     Server-side system for Endurance-based modifiers.
///     Handles server-only events: fire protection, explosion resistance, and metabolism speed.
///     HP thresholds are handled via CFGetMobThresholdModifierEvent in the shared base class.
/// </summary>
public sealed class CFEnduranceModifierSystem : Shared._Forge.Special.Modifiers.CFEnduranceModifierSystem
{
    [Dependency] private readonly CFMobThresholdModifierSystem _thresholdModifier = default!;
    [Dependency] private readonly SharedStaminaSystem _stamina = default!;

    /// <summary>
    ///     Damage types affected by Endurance resistance.
    ///     All use the same formula: END 1 = +20% damage, END 5 = normal, END 10 = -20% damage.
    /// </summary>
    private static readonly string[] EnduranceDamageTypes = { "Radiation", "Poison", "Cold", "Asphyxiation" };

    public override void Initialize()
    {
        base.Initialize();

        // Server-only event-based modifiers (fire, explosion, metabolism events are server-authoritative)
        SubscribeLocalEvent<CFSpecialComponent, GetFireProtectionEvent>(OnGetFireProtection);
        SubscribeLocalEvent<CFSpecialComponent, GetExplosionResistanceEvent>(OnGetExplosionResistance);
        SubscribeLocalEvent<CFSpecialComponent, GetMetabolicMultiplierEvent>(OnGetMetabolicMultiplier);

        // Radiation damage modifier
        SubscribeLocalEvent<CFSpecialComponent, DamageModifyEvent>(OnDamageModify);
    }

    #region Public API

    /// <summary>
    ///     Updates HP thresholds and stamina based on all modifier sources (Endurance, perks, etc.).
    ///     Called from CFSpecialSystem on MapInit, stat changes, and finalization.
    /// </summary>
    public void UpdateEnduranceModifiers(EntityUid uid)
    {
        // Delegate to the centralized threshold modifier system
        // This will raise CFGetMobThresholdModifierEvent to collect all multipliers
        _thresholdModifier.UpdateThresholds(uid);

        // Update stamina threshold modifier
        UpdateStaminaModifier(uid);
    }

    /// <summary>
    ///     Updates stamina threshold modifier based on Endurance.
    ///     END 1 = 70% max stamina, END 5 = 100%, END 10 = 150%.
    /// </summary>
    public void UpdateStaminaModifier(EntityUid uid)
    {
        var endurance = Special.GetStat(uid, CFSpecialStatType.Endurance);
        var multiplier = GetStaminaMultiplier(endurance);

        var modifier = EnsureComp<StaminaModifierComponent>(uid);
        _stamina.SetModifier(uid, multiplier, comp: modifier);
    }

    #endregion

    #region Event Handlers

    /// <summary>
    ///     Modifies fire damage based on Endurance.
    ///     END 1 = +20% fire damage, END 5 = normal, END 10 = -20% fire damage.
    /// </summary>
    private void OnGetFireProtection(Entity<CFSpecialComponent> ent, ref GetFireProtectionEvent args)
    {
        var endurance = Special.GetStat(ent.Owner, CFSpecialStatType.Endurance);
        var damageMultiplier = GetDamageMultiplier(endurance);

        // Fire protection multiplier is damage multiplier
        // Higher multiplier = more damage taken
        args.Multiplier *= damageMultiplier;
    }

    /// <summary>
    ///     Modifies explosion damage based on Endurance.
    ///     END 1 = +20% explosion damage, END 5 = normal, END 10 = -20% explosion damage.
    /// </summary>
    private void OnGetExplosionResistance(Entity<CFSpecialComponent> ent, ref GetExplosionResistanceEvent args)
    {
        var endurance = Special.GetStat(ent.Owner, CFSpecialStatType.Endurance);
        var damageMultiplier = GetDamageMultiplier(endurance);

        // DamageCoefficient is multiplied with damage, so higher = more damage
        args.DamageCoefficient *= damageMultiplier;
    }

    /// <summary>
    ///     Modifies metabolism speed based on Endurance.
    ///     END 1 = 70% metabolism speed, END 5 = normal, END 10 = 150% metabolism speed.
    /// </summary>
    private void OnGetMetabolicMultiplier(Entity<CFSpecialComponent> ent, ref GetMetabolicMultiplierEvent args)
    {
        var endurance = Special.GetStat(ent.Owner, CFSpecialStatType.Endurance);
        args.Multiplier *= GetMetabolismMultiplier(endurance);
    }

    /// <summary>
    ///     Modifies environmental damage based on Endurance.
    ///     Affects: Radiation, Poison, Cold, Asphyxiation.
    ///     END 1 = +20% damage, END 5 = normal, END 10 = -20% damage.
    /// </summary>
    private void OnDamageModify(Entity<CFSpecialComponent> ent, ref DamageModifyEvent args)
    {
        var endurance = Special.GetStat(ent.Owner, CFSpecialStatType.Endurance);
        var multiplier = GetDamageMultiplier(endurance);

        foreach (var damageType in EnduranceDamageTypes)
        {
            if (args.Damage.DamageDict.TryGetValue(damageType, out var damage))
                args.Damage.DamageDict[damageType] = damage * multiplier;
        }
    }

    #endregion
}
