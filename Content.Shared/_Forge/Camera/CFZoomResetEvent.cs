// ═══════════════════════════════════════════════════════════════════════════
// FORGE: Zoom reset event for stat-based vision modifiers
// Allows systems to re-apply zoom after ResetZoom() (e.g., Perception stat).
// Used by: Content.Shared/_Forge/Special/Modifiers/CFPerceptionModifierSystem.cs
// ═══════════════════════════════════════════════════════════════════════════

namespace Content.Shared._Forge.Camera;

/// <summary>
///     Raised AFTER zoom is reset to default.
///     Allows systems to re-apply stat-based zoom modifiers (e.g., Perception).
/// </summary>
[ByRefEvent]
public record struct CFZoomResetEvent;

// ═══════════════════════════════════════════════════════════════════════════
