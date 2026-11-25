using Content.Shared._Forge.Experience;
using Content.Shared._Forge.PowerArmor;
using Content.Shared._Forge.Special;
using Content.Shared._Forge.Special.Modifiers;
using Content.Shared.Mobs;
using Robust.Shared.Player;

namespace Content.Server._Forge.Experience;

/// <summary>
/// Server-side experience system.
/// Handles kill tracking integration and XP awarding.
/// </summary>
public sealed class CFExperienceSystem : CFSharedExperienceSystem
{
    public override void Initialize()
    {
        base.Initialize();

        // Subscribe to mob death events for XP-giving entities
        SubscribeLocalEvent<CFExperienceValueComponent, MobStateChangedEvent>(OnMobStateChanged);
    }

    private void OnMobStateChanged(Entity<CFExperienceValueComponent> victim, ref MobStateChangedEvent args)
    {
        // Only process death
        if (args.NewMobState != MobState.Dead)
            return;

        // Don't process repeated death
        if (args.OldMobState == MobState.Dead)
            return;

        // Is there a killer?
        if (args.Origin is not { } killer)
            return;

        // Power Armor: redirect XP to stored pilot body
        var xpRecipient = killer;
        if (TryComp<CFPowerArmorComponent>(killer, out var armor) &&
            armor.StoredPilotBody is { } pilotBody)
        {
            xpRecipient = pilotBody;
        }

        // Is recipient a player? (check ActorComponent on original killer for Power Armor,
        // since pilot body in container won't have it)
        if (!HasComp<ActorComponent>(killer))
            return;

        // Does recipient have CFExperienceComponent?
        if (!TryComp<CFExperienceComponent>(xpRecipient, out var xpComp))
            return;

        // Increment kill counter (ALWAYS, even at max level)
        xpComp.TotalKills++;

        // Award XP if not at max level
        if (!IsMaxLevel((xpRecipient, xpComp)))
        {
            var baseXP = victim.Comp.BaseXP * victim.Comp.Level;
            var xpMultiplier = 1.0f;

            // Apply Intelligence bonus from recipient (pilot's stats)
            if (TryComp<CFSpecialComponent>(xpRecipient, out var specialComp))
            {
                var intelligence = specialComp.Stats.GetValueOrDefault(CFSpecialStatType.Intelligence, 5);
                xpMultiplier = CFIntelligenceModifierSystem.GetXPMultiplier(intelligence);
            }

            var xpAmount = (int)(baseXP * xpMultiplier);
            AwardExperience((xpRecipient, xpComp), xpAmount);
        }
        else
        {
            Dirty(xpRecipient, xpComp); // Save kill counter only
        }
    }

    /// <summary>
    /// Award XP to an entity and handle level-ups.
    /// </summary>
    public void AwardExperience(Entity<CFExperienceComponent> ent, int xpAmount)
    {
        if (xpAmount <= 0)
            return;

        var oldLevel = ent.Comp.Level;
        ent.Comp.CurrentXP += xpAmount;

        // Raise XP gained event
        var gainEvent = new CFExperienceGainedEvent(ent, xpAmount, ent.Comp.CurrentXP);
        RaiseLocalEvent(ent, ref gainEvent);

        // Check for level-ups
        CheckLevelUp(ent, oldLevel);

        Dirty(ent); // Mark for network sync
    }

    private void CheckLevelUp(Entity<CFExperienceComponent> ent, int oldLevel)
    {
        var proto = GetProgressionPrototype(ent.Comp.ProgressionId);
        if (proto == null)
            return;

        var totalXP = ent.Comp.CurrentXP;
        var currentLevel = ent.Comp.Level;
        var skillPointsGained = 0;

        // Process all level-ups (may skip multiple levels)
        while (currentLevel < proto.MaxLevel)
        {
            var nextEntry = proto.GetLevelEntry(currentLevel + 1);
            if (nextEntry == null)
                break;

            if (totalXP >= nextEntry.XPRequired)
            {
                totalXP -= nextEntry.XPRequired;
                currentLevel++;
                skillPointsGained += nextEntry.SkillPoints;
            }
            else
            {
                break;
            }
        }

        // Apply level-up if occurred
        if (currentLevel > oldLevel)
        {
            ent.Comp.Level = currentLevel;
            ent.Comp.CurrentXP = totalXP; // Remaining XP after level-ups
            ent.Comp.AvailableSkillPoints += skillPointsGained;

            var levelUpEvent = new CFLevelUpEvent(ent, oldLevel, currentLevel, skillPointsGained);
            RaiseLocalEvent(ent, ref levelUpEvent);

            // TODO: Play level-up sound/effect, show popup
        }
    }

    /// <summary>
    /// Spend skill points (called by skill system).
    /// Returns true if points were available and spent.
    /// </summary>
    public bool TrySpendSkillPoints(EntityUid entity, int pointCost)
    {
        if (!TryComp<CFExperienceComponent>(entity, out var xpComp))
            return false;

        if (xpComp.AvailableSkillPoints < pointCost)
            return false;

        xpComp.AvailableSkillPoints -= pointCost;
        Dirty(entity, xpComp);
        return true;
    }

    /// <summary>
    /// Add skill points directly (for admin/debug purposes).
    /// </summary>
    public void AddSkillPoints(EntityUid entity, int points)
    {
        if (!TryComp<CFExperienceComponent>(entity, out var xpComp))
            return;

        xpComp.AvailableSkillPoints += points;
        Dirty(entity, xpComp);
    }
}
