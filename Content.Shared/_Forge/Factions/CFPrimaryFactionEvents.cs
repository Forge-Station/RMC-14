using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Factions;

/// <summary>
///     Raised when an entity's personal reputation changes.
/// </summary>
[ByRefEvent]
public record struct CFPersonalReputationChangedEvent(
    EntityUid Entity,
    ProtoId<CFPrimaryFactionPrototype> Faction,
    int OldReputation,
    int NewReputation,
    CFReputationLevel OldLevel,
    CFReputationLevel NewLevel);

/// <summary>
///     Raised when global faction-to-faction reputation changes.
/// </summary>
[ByRefEvent]
public record struct CFGlobalReputationChangedEvent(
    ProtoId<CFPrimaryFactionPrototype> SourceFaction,
    ProtoId<CFPrimaryFactionPrototype> TargetFaction,
    int OldReputation,
    int NewReputation);

/// <summary>
///     Raised when an entity's reputation level changes (crosses threshold).
///     Used for popup notifications.
/// </summary>
[ByRefEvent]
public record struct CFReputationLevelChangedEvent(
    EntityUid Entity,
    ProtoId<CFPrimaryFactionPrototype> Faction,
    CFReputationLevel OldLevel,
    CFReputationLevel NewLevel,
    bool IsImprovement);

/// <summary>
///     Raised when a player kills a faction member.
///     Before reputation is applied - can be cancelled or modified.
/// </summary>
[ByRefEvent]
public record struct CFPlayerKilledFactionMemberEvent(
    EntityUid Killer,
    EntityUid Victim,
    ProtoId<CFPrimaryFactionPrototype> KillerFaction,
    ProtoId<CFPrimaryFactionPrototype> VictimFaction,
    int PersonalPenalty,
    int GlobalPenalty,
    bool Cancelled = false);
