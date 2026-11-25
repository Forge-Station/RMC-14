using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Factions;

/// <summary>
///     Data transfer object for displaying faction reputation in UI.
///     Sent from server to client as part of SPECIAL BUI state.
/// </summary>
[Serializable, NetSerializable]
public sealed class CFReputationDisplayData
{
    /// <summary>
    ///     Faction prototype ID.
    /// </summary>
    public ProtoId<CFPrimaryFactionPrototype> FactionId;

    /// <summary>
    ///     Localized faction name for display.
    /// </summary>
    public string FactionName = string.Empty;

    /// <summary>
    ///     Current reputation value (-100 to +100).
    /// </summary>
    public int ReputationValue;

    /// <summary>
    ///     Current reputation level (Vilified to Idolized).
    /// </summary>
    public CFReputationLevel Level;

    public CFReputationDisplayData()
    {
    }

    public CFReputationDisplayData(
        ProtoId<CFPrimaryFactionPrototype> factionId,
        string factionName,
        int reputationValue,
        CFReputationLevel level)
    {
        FactionId = factionId;
        FactionName = factionName;
        ReputationValue = reputationValue;
        Level = level;
    }
}
