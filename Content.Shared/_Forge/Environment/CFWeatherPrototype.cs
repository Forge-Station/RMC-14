using Robust.Shared.Prototypes;
using Content.Shared.Weather;

namespace Content.Shared._Forge.Environment;

/// <summary>
///     Forge-specific weather prototype with extended information.
///     References base WeatherPrototype for visualization.
/// </summary>
[Prototype("cfWeather")]
public sealed class CFWeatherPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    ///     Reference to base WeatherPrototype for visualization.
    ///     Can be null for "no weather" (Clear).
    /// </summary>
    [DataField("baseWeather")]
    public ProtoId<WeatherPrototype>? BaseWeather { get; private set; }

    /// <summary>
    ///     Localizable weather name
    /// </summary>
    [DataField("name", required: true)]
    public string Name { get; private set; } = string.Empty;

    /// <summary>
    ///     Localizable weather description
    /// </summary>
    [DataField("description")]
    public string Description { get; private set; } = string.Empty;

    /// <summary>
    ///     Weather effects (PLACEHOLDER for future use).
    ///     Examples: thunder during rain, sand vortexes during storm.
    ///     TODO Forge: Implement effects system
    /// </summary>
    [DataField("effects")]
    public List<string> Effects { get; private set; } = new();
}
