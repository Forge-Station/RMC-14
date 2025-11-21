using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Environment;

/// <summary>
///     Группа погодных явлений с весами вероятности.
///     Аналог категорий в uplink_catalog.
/// </summary>
[Prototype("cfWeatherGroup")]
public sealed class CFWeatherGroupPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    ///     Локализуемое название группы
    /// </summary>
    [DataField("name")]
    public string Name { get; private set; } = string.Empty;

    /// <summary>
    ///     Локализуемое описание группы
    /// </summary>
    [DataField("description")]
    public string Description { get; private set; } = string.Empty;

    /// <summary>
    ///     Список типов погоды с весами вероятности
    /// </summary>
    [DataField("weatherTypes", required: true)]
    public List<CFWeatherTypeWeight> WeatherTypes { get; private set; } = new();

    /// <summary>
    ///     Закэшированная сумма всех весов (оптимизация).
    ///     Вычисляется один раз при загрузке прототипа.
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
    ///     ID прототипа CFWeatherPrototype
    /// </summary>
    [DataField("id", required: true)]
    public ProtoId<CFWeatherPrototype> Id { get; private set; }

    /// <summary>
    ///     Относительный вес вероятности (чем больше, тем чаще)
    /// </summary>
    [DataField("weight")]
    public int Weight { get; private set; } = 1;
}
