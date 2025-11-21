namespace Content.Server._Forge.Environment;

/// <summary>
///     Категории seed для разных подсистем окружения.
///     Обеспечивает независимую генерацию для каждой системы.
/// </summary>
public enum SeedCategory
{
    Clouds = 1,
    Weather = 2,
    Fog = 3,
    Temperature = 4
}
