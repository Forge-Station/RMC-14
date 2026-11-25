using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Squads;

/// <summary>
///     Component marking an entity as the squad leader.
///     Leader has additional permissions: rename, set callsigns, kick, disband.
/// </summary>
/// <remarks>
///     Only one leader per squad. Leader cannot leave, only disband.
///     If leader dies or disconnects, squad is disbanded.
/// </remarks>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(CFSharedSquadSystem))]
public sealed partial class CFSquadLeaderComponent : Component
{
    /// <summary>
    ///     EntityUid of the squad this entity leads.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid Squad;
}
