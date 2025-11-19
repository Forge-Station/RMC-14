using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Maths;
using Robust.Shared.Utility;

namespace Content.Shared._Forge.Environment.Components;

/// <summary>
///     Optional map component that subscribes to global cloud state.
///     Cloud values are received from CFRoundEnvironmentComponent.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CFMapCloudComponent : Component
{
    /// <summary>
    ///     Whether clouds are currently active (read-only, updated by system).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public bool CloudsActive = false;

    /// <summary>
    ///     Current cloud opacity [0.0-1.0] (read-only, updated by system).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public float CloudOpacity = 0f;

    /// <summary>
    ///     Cloud drift direction and speed (read-only, updated by system).
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public Vector2 CloudDrift = Vector2.Zero;

    // ===== RENDERING CONFIGURATION (editable) =====

    /// <summary>
    ///     Alpha multiplier applied to cloud rendering.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float Opacity = 1f;

    /// <summary>
    ///     Scale factor for cloud texture.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float Scale = 6f;

    /// <summary>
    ///     Tint color for clouds.
    /// </summary>
    [DataField, AutoNetworkedField]
    public Color Tint = Color.White;

    /// <summary>
    ///     Path to cloud texture.
    /// </summary>
    [DataField, AutoNetworkedField]
    public ResPath TexturePath = new("/Textures/_Forge/Parallaxes/Shadows.png");

    /// <summary>
    ///     Shader for stencil masking.
    /// </summary>
    [DataField, AutoNetworkedField]
    public string MaskShaderPrototype = "StencilMask";

    /// <summary>
    ///     Shader for drawing clouds through mask.
    /// </summary>
    [DataField, AutoNetworkedField]
    public string DrawShaderPrototype = "StencilDraw";

    /// <summary>
    ///     Whether to respect weather blockers (roofs, etc).
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool RespectWeatherBlockers = true;
}
