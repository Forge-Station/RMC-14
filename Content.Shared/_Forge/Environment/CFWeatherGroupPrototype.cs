using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Environment;

/// <summary>
///     Weather event group with probability weights.
///     Similar to uplink_catalog categories.
/// </summary>
[Prototype("cfWeatherGroup")]
public sealed class CFWeatherGroupPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    ///     Localizable group name
    /// </summary>
    [DataField("name")]
    public string Name { get; private set; } = string.Empty;

    /// <summary>
    ///     Localizable group description
    /// </summary>
    [DataField("description")]
    public string Description { get; private set; } = string.Empty;

    /// <summary>
    ///     List of weather types with probability weights
    /// </summary>
    [DataField("weatherTypes", required: true)]
    public List<CFWeatherTypeWeight> WeatherTypes { get; private set; } = new();

    /// <summary>
    ///     Cached sum of all weights (optimization).
    ///     Calculated once when prototype is loaded.
    /// </summary>
    public int TotalWeight { get; private set; }

    public void CacheFields()
    {
        TotalWeight = 0;
        foreach (var weatherType in WeatherTypes)
        {
            TotalWeight += weatherType.Weight;
        }
    }
}

[DataDefinition]
public sealed partial class CFWeatherTypeWeight
{
    /// <summary>
    ///     CFWeatherPrototype ID
    /// </summary>
    [DataField("id", required: true)]
    public ProtoId<CFWeatherPrototype> Id { get; private set; }

    /// <summary>
    ///     Relative probability weight (higher = more frequent)
    /// </summary>
    [DataField("weight")]
    public int Weight { get; private set; } = 1;
}
