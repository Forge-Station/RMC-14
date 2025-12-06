using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Mount.Components;

/// <summary>
///     Automatically added when entity buckles to a mountable entity.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(CFSharedMountSystem))]
public sealed partial class CFRiderComponent : Component
{
    [ViewVariables, AutoNetworkedField]
    public EntityUid? Mount;
}
