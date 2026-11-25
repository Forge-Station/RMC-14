using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Squads;

/// <summary>
///     Component marking an entity as a squad member.
///     References the squad entity they belong to.
/// </summary>
/// <remarks>
///     Added to both leaders and regular members.
///     Check <see cref="CFSquadLeaderComponent"/> to determine if entity is leader.
///     Squad UI is accessed via the SPECIAL window's Squad tab.
/// </remarks>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(CFSharedSquadSystem))]
public sealed partial class CFSquadMemberComponent : Component
{
    /// <summary>
    ///     EntityUid of the squad this member belongs to.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid Squad;
}
