using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Crafting.StatusEffects;

/// <summary>
/// Tracks how many crafting-induced blindness effects are applied to a target so we only clear the blindness we added.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CFTemporaryBlindnessMarkerComponent : Component
{
    [DataField]
    public int Count;

    [DataField]
    public bool HadBlindnessBefore;
}
