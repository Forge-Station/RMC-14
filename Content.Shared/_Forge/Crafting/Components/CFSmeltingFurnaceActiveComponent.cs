using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Crafting.Components;

/// <summary>
/// Marker component for furnaces that need per-frame processing.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CFSmeltingFurnaceActiveComponent : Component
{
}
