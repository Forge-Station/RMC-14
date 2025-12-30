using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Crafting.Components;

/// <summary>
/// Component for recycler workbench entities that disassemble items into resources.
/// Contains two containers: input (items to recycle) and output (recycled resources).
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CFRecyclerWorkbenchComponent : Component
{
    [DataField]
    public string InputContainerId = "cf_recycler_input";

    [DataField]
    public string OutputContainerId = "cf_recycler_output";

    [DataField, AutoNetworkedField]
    public float BaseTimePerItem = 0.5f;

    [DataField, AutoNetworkedField]
    public float BaseFixedTime = 1.0f;

    [DataField, AutoNetworkedField]
    public float MaxRecycleTime = 10.0f;

    [DataField, AutoNetworkedField]
    public float RecycleSpeed = 1.0f;

    [DataField]
    public SoundSpecifier? RecycleSound;

    [DataField]
    public EntityWhitelist? InputWhitelist;

    [DataField, AutoNetworkedField]
    public bool IsRecycling;
}
