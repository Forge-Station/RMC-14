using Robust.Shared.Prototypes;
using Content.Shared.Weather;

namespace Content.Shared._Forge.Environment;

/// <summary>
///     Forge-специфичный прототип погоды с расширенной информацией.
///     Ссылается на базовый WeatherPrototype для визуализации.
/// </summary>
[Prototype("cfWeather")]
public sealed class CFWeatherPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    ///     Ссылка на базовый WeatherPrototype для визуализации.
    ///     Может быть null для "отсутствие погоды" (Clear).
    /// </summary>
    [DataField("baseWeather")]
    public ProtoId<WeatherPrototype>? BaseWeather { get; private set; }

    /// <summary>
    ///     Локализуемое название погоды
    /// </summary>
    [DataField("name", required: true)]
    public string Name { get; private set; } = string.Empty;

    /// <summary>
    ///     Локализуемое описание погоды
    /// </summary>
    [DataField("description")]
    public string Description { get; private set; } = string.Empty;

    /// <summary>
    ///     Погодные эффекты (ЗАГЛУШКА на будущее).
    ///     Примеры: гроза во время дождя, песчаные вихри при буре.
    ///     TODO Forge: Реализовать систему эффектов
    /// </summary>
    [DataField("effects")]
    public List<string> Effects { get; private set; } = new();
}
