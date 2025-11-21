using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization;
using Robust.Shared.Prototypes;
using Robust.Shared.Maths;
using Content.Shared.Weather;

namespace Content.Shared._Forge.Environment.Components;

/// <summary>
///     Global round environment controller component.
///     Should be placed on the main map entity to enable environment simulation.
///     Manages time of day, temperature, and cloud states for the entire round.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CFRoundEnvironmentComponent : Component
{
    // ===== CONFIGURATION (editable in YAML) =====

    /// <summary>
    ///     Biome type for this round (Desert, Jungle, Arctic, Temperate, etc.)
    /// </summary>
    [DataField]
    public string Biome = "Desert";


    // ===== COMPUTED TIME STATE (read-only, networked) =====

    /// <summary>
    ///     Current day number of the round.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public long CurrentDay = 0;

    /// <summary>
    ///     Current hour [0-23].
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public int CurrentHour = 6;

    /// <summary>
    ///     Current minute [0-59].
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public int CurrentMinute = 0;

    /// <summary>
    ///     Normalized time of day [0.0-1.0) where 0.0 is day start.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public float NormalizedTime = 0.25f;

    /// <summary>
    ///     Current phase of day (Day/Night).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public CFDayPhase CurrentPhase = CFDayPhase.Day;

    /// <summary>
    ///     Actual cycle duration in minutes (base duration + jitter).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public float CycleDurationMinutes = 10f;


    // ===== COMPUTED TEMPERATURE STATE (read-only, networked) =====

    /// <summary>
    ///     Current temperature in degrees Kelvin.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public float CurrentTemperature = 290f;


    // ===== COMPUTED CLOUD STATE (read-only, networked) =====

    /// <summary>
    ///     Whether clouds are currently active or fading.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public bool CloudsActive = false;

    /// <summary>
    ///     Current cloud opacity [0.0-1.0].
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public float CloudOpacity = 0f;

    /// <summary>
    ///     Cloud drift direction and speed in world units per second.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public Vector2 CloudDrift = Vector2.Zero;

    // ===== FOG STATE (read-only, networked) =====

    /// <summary>
    ///     Whether fog is currently active/fading.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public bool FogActive = false;

    /// <summary>
    ///     Current fog opacity [0.0-1.0].
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public float FogOpacity = 0f;

    /// <summary>
    ///     Fog color tint.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public Color FogColor = Color.White;

    /// <summary>
    ///     Fog drift direction and speed.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public Vector2 FogDrift = Vector2.Zero;

    // ===== WEATHER STATE (read-only, networked) =====

    /// <summary>
    ///     Current active base weather prototype (for visual effects). Null = no active weather visuals.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public ProtoId<WeatherPrototype>? CurrentBaseWeatherProto = null;

    /// <summary>
    ///     Display name of current weather.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public string CurrentWeatherName = string.Empty;

    /// <summary>
    ///     Description of current weather.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public string CurrentWeatherDescription = string.Empty;

    /// <summary>
    ///     Weather effects (placeholder for future use).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public List<string> CurrentWeatherEffects = new();

    /// <summary>
    ///     Whether weather visuals/effects are currently active.
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public bool WeatherActive = false;
}
