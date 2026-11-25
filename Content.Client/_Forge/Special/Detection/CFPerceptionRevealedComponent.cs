namespace Content.Client._Forge.Special.Detection;

/// <summary>
/// Client-side runtime marker component for tracking entities currently revealed
/// to the local player based on their Perception stat.
/// Added when entity enters detection range, removed when fade-out animation completes.
/// This is purely a marker - no data storage needed.
/// </summary>
[RegisterComponent, Access(typeof(CFPerceptionDetectionSystem))]
public sealed partial class CFPerceptionRevealedComponent : Component
{
}
