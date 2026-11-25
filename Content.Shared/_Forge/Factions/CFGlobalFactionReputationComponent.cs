using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Factions;

/// <summary>
///     Global round-wide component storing faction-to-faction reputation.
///     Spawned in Nullspace at round start, destroyed at round end.
/// </summary>
/// <remarks>
///     Pattern follows CFRoundSeedComponent - single entity in Nullspace with PVS override.
///     All faction pairs start at 0 (neutral) at round start.
/// </remarks>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(CFSharedPrimaryFactionSystem))]
public sealed partial class CFGlobalFactionReputationComponent : Component
{
    /// <summary>
    ///     Faction-to-faction reputation mapping.
    ///     Key: Source faction ID
    ///     Value: Dictionary of target faction ID to reputation (-1000 to +1000).
    /// </summary>
    /// <remarks>
    ///     Reputation is directional: NCR -> Legion != Legion -> NCR.
    ///     All pairs start at 0 (neutral) at round start.
    /// </remarks>
    [DataField, AutoNetworkedField]
    public Dictionary<ProtoId<CFPrimaryFactionPrototype>,
        Dictionary<ProtoId<CFPrimaryFactionPrototype>, int>> FactionReputation = new();

    /// <summary>
    ///     Configuration prototype for global reputation values.
    /// </summary>
    [DataField]
    public ProtoId<CFReputationConfigPrototype> ConfigId = "CFDefaultReputationConfig";
}
