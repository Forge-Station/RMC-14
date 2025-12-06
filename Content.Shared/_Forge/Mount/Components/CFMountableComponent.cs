using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Mount.Components;

/// <summary>
///     Controls rider positioning, movement speed, and input relay.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(CFSharedMountSystem))]
public sealed partial class CFMountableComponent : Component
{
    [ViewVariables, AutoNetworkedField]
    public EntityUid? Rider;

    [DataField]
    public float MountedSpeed = 1.5f;

    [DataField]
    public bool ControlMovement = true;
}
