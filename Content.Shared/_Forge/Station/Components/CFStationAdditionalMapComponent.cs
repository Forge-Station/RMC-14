using Robust.Shared.GameStates;
using Robust.Shared.Utility;

namespace Content.Shared._Forge.Station.Components;

/// <summary>
/// Additional station maps to load alongside the main station map.
/// Atmosphere and environment components must be added explicitly in the map YAML if needed.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CFStationAdditionalMapComponent : Component
{
    [DataField(required: true), AutoNetworkedField]
    public List<ResPath> MapPaths = [];

    [DataField, AutoNetworkedField]
    public bool DoMapInit = true;
}
