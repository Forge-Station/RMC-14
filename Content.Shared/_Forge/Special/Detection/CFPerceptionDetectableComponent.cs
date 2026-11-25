using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Special.Detection;

/// <summary>
/// Marker component for entities that can be detected based on player's Perception stat.
/// Entities with this component are invisible to CFSpecial players beyond their detection range.
/// Detection range equals Perception value directly (PER 1 = 1 tile, PER 10 = 10 tiles).
/// Non-CFSpecial players see these entities normally.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CFPerceptionDetectableComponent : Component
{
    /// <summary>
    /// Original sprite alpha before hiding. Used to restore visibility.
    /// Client-only, not networked.
    /// </summary>
    [ViewVariables]
    public float OriginalAlpha = 1f;
}
