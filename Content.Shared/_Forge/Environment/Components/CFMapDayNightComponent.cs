using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Environment.Components;

/// <summary>
///     Optional map component that subscribes to global time of day.
///     All time values are received from CFRoundEnvironmentComponent.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CFMapDayNightComponent : Component
{
    /// <summary>
    ///     Current hour [0-23] (read-only, updated by system).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public int Hour = 6;

    /// <summary>
    ///     Current minute [0-59] (read-only, updated by system).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public int Minute = 0;

    /// <summary>
    ///     Normalized time of day [0.0-1.0) (read-only, updated by system).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public float NormalizedTime = 0f;

    /// <summary>
    ///     Current day phase (read-only, updated by system).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public CFDayPhase Phase = CFDayPhase.Day;

    /// <summary>
    ///     Current day number (read-only, updated by system).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public long DayNumber = 1;

    /// <summary>
    ///     Whether to apply lighting changes based on time of day.
    /// </summary>
    [DataField]
    public bool EnableLightCycle = true;

    /// <summary>
    ///     Pending initialization flag for LightCycle (internal use by system).
    ///     True if this map needs LightCycle setup but CFRoundEnvironmentComponent wasn't ready yet.
    /// </summary>
    [ViewVariables(VVAccess.ReadOnly)]
    public bool PendingLightCycleInit = false;
}
