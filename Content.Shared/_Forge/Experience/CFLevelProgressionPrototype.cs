using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Experience;

/// <summary>
/// Defines level thresholds and skill point rewards for progression.
/// </summary>
/// <remarks>
/// Players start at level 0. The first entry in Levels should be level 1.
/// MaxLevel is determined by the last entry in the Levels list.
/// </remarks>
[Prototype("cfLevelProgression")]
public sealed partial class CFLevelProgressionPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// List of levels with XP requirements and rewards.
    /// First entry should be level 1 (first achievable from starting level 0).
    /// </summary>
    [DataField(required: true)]
    public List<CFLevelEntry> Levels = new();

    /// <summary>
    /// Maximum achievable level (from prototype).
    /// </summary>
    public int MaxLevel => Levels.Count > 0 ? Levels[^1].Level : 0;

    /// <summary>
    /// Get level entry by level number.
    /// </summary>
    public CFLevelEntry? GetLevelEntry(int level)
    {
        foreach (var entry in Levels)
        {
            if (entry.Level == level)
                return entry;
        }
        return null;
    }
}

/// <summary>
/// Defines a single level's XP requirement and skill point reward.
/// </summary>
[DataDefinition, Serializable, NetSerializable]
public sealed partial class CFLevelEntry
{
    /// <summary>
    /// The level number (1, 2, 3, ...).
    /// </summary>
    [DataField(required: true)]
    public int Level;

    /// <summary>
    /// XP required to reach this level from the previous level.
    /// </summary>
    [DataField(required: true)]
    public int XPRequired;

    /// <summary>
    /// Number of skill points awarded upon reaching this level.
    /// </summary>
    [DataField]
    public int SkillPoints = 1;
}
