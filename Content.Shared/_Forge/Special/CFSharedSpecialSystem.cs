using Content.Shared._Forge.PowerArmor;
using Robust.Shared.Player;

namespace Content.Shared._Forge.Special;

/// <summary>
///     Shared system for S.P.E.C.I.A.L. character stats.
///     Handles action events, UI toggling, and provides API for modifier systems.
/// </summary>
public abstract class CFSharedSpecialSystem : EntitySystem
{
    [Dependency] private readonly SharedUserInterfaceSystem _ui = null!;

    public override void Initialize()
    {
        SubscribeLocalEvent<CFSpecialComponent, CFOpenSpecialActionEvent>(OnOpenAction);
        SubscribeLocalEvent<CFPowerArmorComponent, CFOpenSpecialActionEvent>(OnOpenActionPowerArmor);
    }

    private void OnOpenAction(Entity<CFSpecialComponent> ent, ref CFOpenSpecialActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        ToggleSpecialUI(ent.Owner, args.Performer);
    }

    /// <summary>
    ///     Handles opening SPECIAL UI from Power Armor.
    ///     Opens the UI on the stored pilot body, not on the armor itself.
    /// </summary>
    private void OnOpenActionPowerArmor(Entity<CFPowerArmorComponent> ent, ref CFOpenSpecialActionEvent args)
    {
        if (args.Handled)
            return;

        // Need stored pilot body with CFSpecialComponent
        if (ent.Comp.StoredPilotBody is not { } pilotBody)
            return;

        if (!HasComp<CFSpecialComponent>(pilotBody))
            return;

        args.Handled = true;

        // Open UI on pilot body (not on armor)
        // The performer is the armor (player's current body)
        ToggleSpecialUI(pilotBody, args.Performer);
    }

    /// <summary>
    ///     Toggles the SPECIAL UI open/closed for a user.
    /// </summary>
    protected void ToggleSpecialUI(EntityUid owner, EntityUid user)
    {
        if (_ui.IsUiOpen(owner, CFSpecialUiKey.Key, user))
        {
            _ui.CloseUi(owner, CFSpecialUiKey.Key, user);
            return;
        }

        _ui.TryOpenUi(owner, CFSpecialUiKey.Key, user);
    }

    #region Public API for Modifier Systems

    /// <summary>
    ///     Gets the value of a specific stat for an entity.
    ///     Returns <see cref="CFSpecial.DefaultStatValue"/> if entity doesn't have the component.
    ///     For Power Armor, returns the stored pilot's stats.
    /// </summary>
    /// <param name="entity">The entity to check.</param>
    /// <param name="stat">The stat type to get.</param>
    /// <returns>The stat value, or default if not found.</returns>
    public int GetStat(EntityUid entity, CFSpecialStatType stat)
    {
        // Power Armor inherits stats from stored pilot body
        if (TryComp<CFPowerArmorComponent>(entity, out var armor) &&
            armor.StoredPilotBody is { } pilotBody &&
            TryComp<CFSpecialComponent>(pilotBody, out var pilotSpecial))
        {
            return pilotSpecial.Stats.GetValueOrDefault(stat, CFSpecial.DefaultStatValue);
        }

        if (!TryComp<CFSpecialComponent>(entity, out var comp))
            return CFSpecial.DefaultStatValue;

        return comp.Stats.GetValueOrDefault(stat, CFSpecial.DefaultStatValue);
    }

    /// <summary>
    ///     Checks if an entity meets a minimum stat threshold.
    /// </summary>
    /// <param name="entity">The entity to check.</param>
    /// <param name="stat">The stat type to check.</param>
    /// <param name="threshold">The minimum required value.</param>
    /// <returns>True if stat >= threshold.</returns>
    public bool HasStatThreshold(EntityUid entity, CFSpecialStatType stat, int threshold)
    {
        return GetStat(entity, stat) >= threshold;
    }

    /// <summary>
    ///     Gets all stat values for an entity.
    ///     Returns default values if entity doesn't have the component.
    ///     For Power Armor, returns the stored pilot's stats.
    /// </summary>
    public Dictionary<CFSpecialStatType, int> GetAllStats(EntityUid entity)
    {
        // Power Armor inherits stats from stored pilot body
        if (TryComp<CFPowerArmorComponent>(entity, out var armor) &&
            armor.StoredPilotBody is { } pilotBody &&
            TryComp<CFSpecialComponent>(pilotBody, out var pilotSpecial))
        {
            return new Dictionary<CFSpecialStatType, int>(pilotSpecial.Stats);
        }

        if (!TryComp<CFSpecialComponent>(entity, out var comp))
        {
            return new Dictionary<CFSpecialStatType, int>
            {
                { CFSpecialStatType.Strength, CFSpecial.DefaultStatValue },
                { CFSpecialStatType.Perception, CFSpecial.DefaultStatValue },
                { CFSpecialStatType.Endurance, CFSpecial.DefaultStatValue },
                { CFSpecialStatType.Charisma, CFSpecial.DefaultStatValue },
                { CFSpecialStatType.Intelligence, CFSpecial.DefaultStatValue },
                { CFSpecialStatType.Agility, CFSpecial.DefaultStatValue },
                { CFSpecialStatType.Luck, CFSpecial.DefaultStatValue }
            };
        }

        return new Dictionary<CFSpecialStatType, int>(comp.Stats);
    }

    /// <summary>
    ///     Checks if an entity's stats have been finalized.
    /// </summary>
    public bool IsFinalized(EntityUid entity)
    {
        if (!TryComp<CFSpecialComponent>(entity, out var comp))
            return false;

        return comp.IsFinalized;
    }

    /// <summary>
    ///     Gets the total allocated points for an entity.
    /// </summary>
    public int GetTotalAllocated(EntityUid entity)
    {
        if (!TryComp<CFSpecialComponent>(entity, out var comp))
            return CFSpecial.DefaultStatValue * CFSpecial.StatCount;

        var total = 0;
        foreach (var value in comp.Stats.Values)
        {
            total += value;
        }
        return total;
    }

    /// <summary>
    ///     Gets remaining points to allocate for an entity.
    /// </summary>
    public int GetRemainingPoints(EntityUid entity)
    {
        if (!TryComp<CFSpecialComponent>(entity, out var comp))
            return CFSpecial.DefaultTotalPoints - CFSpecial.DefaultStatValue * CFSpecial.StatCount;

        return comp.TotalPoints - GetTotalAllocated(entity);
    }

    #endregion

    #region Validation Helpers

    /// <summary>
    ///     Validates that all stat values are within the allowed range.
    /// </summary>
    public bool ValidateStatValues(
        Dictionary<CFSpecialStatType, int> stats,
        int minValue,
        int maxValue,
        int totalRequired,
        out string? error)
    {
        error = null;

        // Check all 7 stats are present
        if (stats.Count != 7)
        {
            error = $"Expected 7 stats, got {stats.Count}";
            return false;
        }

        var total = 0;
        foreach (var (stat, value) in stats)
        {
            if (value < minValue || value > maxValue)
            {
                error = $"{stat} value {value} out of range [{minValue}, {maxValue}]";
                return false;
            }
            total += value;
        }

        if (total != totalRequired)
        {
            error = $"Total points must equal {totalRequired}, got {total}";
            return false;
        }

        return true;
    }

    #endregion
}
