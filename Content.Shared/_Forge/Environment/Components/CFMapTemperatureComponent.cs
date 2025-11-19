using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Environment.Components;

/// <summary>
///     Optional map component that subscribes to global temperature.
///     Temperature value is received from CFRoundEnvironmentComponent.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CFMapTemperatureComponent : Component
{
    /// <summary>
    ///     Current temperature in Kelvin (read-only, updated by system).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public float CurrentTemperature = 290f;
}
