using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Maths;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Environment.Components;

/// <summary>
///     Optional map component that subscribes to global fog state.
///     Fog values are received from CFRoundEnvironmentComponent.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CFMapFogComponent : Component
{
    /// <summary>
    ///     Whether fog is currently active (read-only, updated by system).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public bool FogActive = false;

    /// <summary>
    ///     Current fog opacity [0.0-1.0] (read-only, updated by system).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public float FogOpacity = 0f;

    /// <summary>
    ///     Fog color tint (read-only, updated by system).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public Color FogColor = Color.White;

    /// <summary>
    ///     Fog drift (read-only, updated by system).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public Vector2 FogDrift = Vector2.Zero;
}
