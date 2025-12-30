using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Crafting.Components;

/// <summary>
/// Marker component for entities that can participate in light crafting recipes.
/// Entities with this component can be combined via InteractUsing events.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CFCraftableComponent : Component
{
}
