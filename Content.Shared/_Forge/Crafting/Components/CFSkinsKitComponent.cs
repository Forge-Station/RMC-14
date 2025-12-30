using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Crafting.Components;

/// <summary>
/// Component for items that are used as kits/tools in light crafting recipes.
/// On examine, shows all light crafting recipes where this entity participates.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CFSkinsKitComponent : Component;
