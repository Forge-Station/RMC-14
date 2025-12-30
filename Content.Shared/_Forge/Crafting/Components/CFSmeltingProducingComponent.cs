using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Crafting.Components;

/// <summary>
/// Marker component added to a smelting furnace when it's actively processing.
/// Similar to LatheProducingComponent - allows efficient querying of only active furnaces.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CFSmeltingProducingComponent : Component
{
    [DataField, AutoNetworkedField]
    public TimeSpan StartTime;

    [DataField, AutoNetworkedField]
    public TimeSpan ProductionLength;
}
