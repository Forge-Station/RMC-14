using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Special;

/// <summary>
///     Component storing S.P.E.C.I.A.L. character stats on a mob entity.
///     Stats can only be finalized once per character lifetime.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
[Access(typeof(CFSharedSpecialSystem))]
public sealed partial class CFSpecialComponent : Component
{
    /// <summary>
    ///     The action entity ID for opening the SPECIAL UI.
    /// </summary>
    [DataField(required: true), AutoNetworkedField]
    public EntProtoId ActionId = "CFActionOpenSpecial";

    /// <summary>
    ///     Reference to the spawned action entity.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid? Action;

    /// <summary>
    ///     Whether stats have been finalized (one-time lock).
    ///     Once true, stats cannot be changed again.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool IsFinalized;

    /// <summary>
    ///     Character stat values. Maps stat type to current value.
    ///     Default is <see cref="CFSpecial.DefaultStatValue"/> for each stat.
    /// </summary>
    [DataField, AutoNetworkedField]
    public Dictionary<CFSpecialStatType, int> Stats = new()
    {
        { CFSpecialStatType.Strength, CFSpecial.DefaultStatValue },
        { CFSpecialStatType.Perception, CFSpecial.DefaultStatValue },
        { CFSpecialStatType.Endurance, CFSpecial.DefaultStatValue },
        { CFSpecialStatType.Charisma, CFSpecial.DefaultStatValue },
        { CFSpecialStatType.Intelligence, CFSpecial.DefaultStatValue },
        { CFSpecialStatType.Agility, CFSpecial.DefaultStatValue },
        { CFSpecialStatType.Luck, CFSpecial.DefaultStatValue }
    };

    /// <summary>
    ///     Minimum value for any stat (cannot go below this).
    /// </summary>
    [DataField]
    public int MinStatValue = CFSpecial.MinStatValue;

    /// <summary>
    ///     Maximum value for any stat (cannot exceed this).
    /// </summary>
    [DataField]
    public int MaxStatValue = CFSpecial.MaxStatValue;

    /// <summary>
    ///     Total points that must be allocated across all stats.
    ///     Default: <see cref="CFSpecial.DefaultTotalPoints"/>.
    /// </summary>
    [DataField]
    public int TotalPoints = CFSpecial.DefaultTotalPoints;
}
