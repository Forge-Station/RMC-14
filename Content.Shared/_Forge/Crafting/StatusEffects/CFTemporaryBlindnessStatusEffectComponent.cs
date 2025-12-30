using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Crafting.StatusEffects;

/// <summary>
/// Marker component for the status effect entity that applies temporary blindness via the new status effect system.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CFTemporaryBlindnessStatusEffectComponent : Component;
