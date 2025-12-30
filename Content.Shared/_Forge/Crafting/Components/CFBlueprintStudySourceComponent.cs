using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Crafting.Components;

/// <summary>
/// Component for items that can be studied at a blueprint table to produce blueprints.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CFBlueprintStudySourceComponent : Component
{
    [DataField(required: true)]
    public List<EntProtoId> StudyBlueprints = new();
}
