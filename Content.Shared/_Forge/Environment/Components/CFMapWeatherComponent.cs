using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Content.Shared.Weather;

namespace Content.Shared._Forge.Environment.Components;

/// <summary>
///     Компонент карты для синхронизации погоды из глобального контроллера.
///     Аналогичен CFMapFogComponent, CFMapCloudComponent.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CFMapWeatherComponent : Component
{
    /// <summary>
    ///     Текущий активный базовый прототип погоды для визуализации.
    ///     null = нет активной погоды.
    ///     Используется CFMapWeatherSystem для вызова WeatherSystem.SetWeather().
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public ProtoId<WeatherPrototype>? CurrentBaseWeatherProto = null;

    /// <summary>
    ///     Название текущей погоды (из CFWeatherPrototype.Name).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public string CurrentWeatherName = string.Empty;

    /// <summary>
    ///     Описание текущей погоды (из CFWeatherPrototype.Description).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public string CurrentWeatherDescription = string.Empty;

    /// <summary>
    ///     Активные эффекты текущей погоды (из CFWeatherPrototype.Effects).
    ///     ЗАГЛУШКА - пока не используется.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public List<string> CurrentWeatherEffects = new();

    /// <summary>
    ///     Активна ли погода на этой карте.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public bool WeatherActive = false;
}
