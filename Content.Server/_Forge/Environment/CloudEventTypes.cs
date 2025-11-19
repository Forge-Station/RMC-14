namespace Content.Server._Forge.Environment;

/// <summary>
///     Represents a scheduled cloud event during a day.
/// </summary>
public sealed class CloudEvent
{
    /// <summary>
    ///     Start time in normalized day time [0.0-1.0).
    /// </summary>
    public float StartTime;

    /// <summary>
    ///     End time in normalized day time [0.0-1.0).
    /// </summary>
    public float EndTime;
}

/// <summary>
///     Cloud layer phase states (server-only state machine).
/// </summary>
public enum CFCloudLayerPhase
{
    /// <summary>
    ///     No clouds active, opacity = 0.
    /// </summary>
    Inactive,

    /// <summary>
    ///     Clouds fading in, opacity increasing.
    /// </summary>
    FadingIn,

    /// <summary>
    ///     Clouds fully active, opacity = 1.
    /// </summary>
    Active,

    /// <summary>
    ///     Clouds fading out, opacity decreasing.
    /// </summary>
    FadingOut,
}
