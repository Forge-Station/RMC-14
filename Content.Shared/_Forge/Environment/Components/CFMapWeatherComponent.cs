using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Content.Shared.Weather;

namespace Content.Shared._Forge.Environment.Components;

/// <summary>
///     Map component for weather synchronization from global controller.
///     Similar to CFMapFogComponent, CFMapCloudComponent.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CFMapWeatherComponent : Component
{
    /// <summary>
    ///     Current active base weather prototype for visualization.
    ///     null = no active weather.
    ///     Used by CFMapWeatherSystem to call WeatherSystem.SetWeather().
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public ProtoId<WeatherPrototype>? CurrentBaseWeatherProto = null;

    /// <summary>
    ///     Current weather name (from CFWeatherPrototype.Name).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public string CurrentWeatherName = string.Empty;

    /// <summary>
    ///     Current weather description (from CFWeatherPrototype.Description).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public string CurrentWeatherDescription = string.Empty;

    /// <summary>
    ///     Current weather active effects (from CFWeatherPrototype.Effects).
    ///     PLACEHOLDER - not yet used.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public List<string> CurrentWeatherEffects = new();

    /// <summary>
    ///     Whether weather is active on this map.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public bool WeatherActive = false;
}
