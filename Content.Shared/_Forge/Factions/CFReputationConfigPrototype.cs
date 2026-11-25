using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Factions;

/// <summary>
///     Configurable reputation values for kills and actions.
///     Pattern similar to DamageModifierSetPrototype.
/// </summary>
/// <remarks>
///     All numeric values can be overridden via YAML prototypes.
/// </remarks>
[Prototype("cfReputationConfig")]
public sealed partial class CFReputationConfigPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    ///     Personal reputation penalty when killing a faction member.
    ///     Applied to killer's reputation with victim's faction.
    /// </summary>
    [DataField]
    public int KillPersonalPenalty = -10;

    /// <summary>
    ///     Global reputation penalty when a player kills enemy faction member.
    ///     Applied to killer's faction reputation with victim's faction.
    ///     Only applies when killer is a player (has ActorComponent).
    /// </summary>
    [DataField]
    public int KillGlobalPenalty = -5;

    /// <summary>
    ///     Personal reputation minimum (cannot go below).
    /// </summary>
    [DataField]
    public int PersonalRepMin = -100;

    /// <summary>
    ///     Personal reputation maximum (cannot exceed).
    /// </summary>
    [DataField]
    public int PersonalRepMax = 100;

    /// <summary>
    ///     Global faction reputation minimum.
    /// </summary>
    [DataField]
    public int GlobalRepMin = -1000;

    /// <summary>
    ///     Global faction reputation maximum.
    /// </summary>
    [DataField]
    public int GlobalRepMax = 1000;

    /// <summary>
    ///     Optional: faction-specific overrides for kill penalties.
    ///     Key: faction ID, Value: personal penalty override.
    /// </summary>
    [DataField]
    public Dictionary<ProtoId<CFPrimaryFactionPrototype>, int> FactionKillOverrides = new();
}
