using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Crafting.Components;

/// <summary>
/// Marks an item as recyclable and defines what resources it yields when processed by a recycler workbench.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CFRecyclableComponent : Component
{
    [DataField(required: true)]
    public List<CFRecycleOutput> Outputs = new();
}

/// <summary>
/// Defines a single resource output from recycling an item.
/// </summary>
[DataDefinition]
[Serializable, NetSerializable]
public sealed partial class CFRecycleOutput
{
    [DataField(required: true)]
    public EntProtoId ProtoId;

    [DataField]
    public int Count = 1;

    [DataField]
    public float Chance = 1.0f;
}
