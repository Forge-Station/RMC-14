namespace Content.Shared._Forge.Experience;

/// <summary>
/// Raised when an entity gains XP.
/// </summary>
[ByRefEvent]
public record struct CFExperienceGainedEvent(EntityUid Entity, int XPAmount, int NewTotal);

/// <summary>
/// Raised when an entity levels up.
/// </summary>
[ByRefEvent]
public record struct CFLevelUpEvent(EntityUid Entity, int OldLevel, int NewLevel, int SkillPointsAwarded);
