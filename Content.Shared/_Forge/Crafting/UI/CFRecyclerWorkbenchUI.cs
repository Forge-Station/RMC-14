using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Crafting.UI;

/// <summary>
/// UI key for the recycler workbench BoundUserInterface.
/// </summary>
[Serializable, NetSerializable]
public enum CFRecyclerWorkbenchUiKey : byte
{
    Key
}

#region Messages

[Serializable, NetSerializable]
public sealed class CFRecyclerInsertMessage : BoundUserInterfaceMessage
{
}

[Serializable, NetSerializable]
public sealed class CFRecyclerRemoveInputMessage(NetEntity entity) : BoundUserInterfaceMessage
{
    public readonly NetEntity TargetEntity = entity;
}

[Serializable, NetSerializable]
public sealed class CFRecyclerExtractAllMessage : BoundUserInterfaceMessage
{
}

[Serializable, NetSerializable]
public sealed class CFRecyclerDisassembleMessage : BoundUserInterfaceMessage
{
}

#endregion

#region State

[Serializable, NetSerializable]
public sealed class CFRecyclerWorkbenchUiState(
    NetEntity workbench,
    List<CFRecyclerInputEntry> inputItems,
    List<CFRecyclerOutputEntry> outputItems,
    List<CFRecyclerEstimatedOutput> estimatedOutputs,
    bool isRecycling,
    bool canRecycle)
    : BoundUserInterfaceState
{
    public NetEntity Workbench { get; } = workbench;

    public List<CFRecyclerInputEntry> InputItems { get; } = inputItems;

    public List<CFRecyclerOutputEntry> OutputItems { get; } = outputItems;

    public List<CFRecyclerEstimatedOutput> EstimatedOutputs { get; } = estimatedOutputs;

    public bool IsRecycling { get; } = isRecycling;

    public bool CanRecycle { get; } = canRecycle;
}

[Serializable, NetSerializable]
public readonly struct CFRecyclerInputEntry(
    NetEntity entity,
    string name,
    string prototypeId,
    int stackCount)
{
    public readonly NetEntity Entity = entity;
    public readonly string Name = name;
    public readonly string PrototypeId = prototypeId;

    public readonly int StackCount = stackCount;
}

[Serializable, NetSerializable]
public readonly struct CFRecyclerOutputEntry(
    NetEntity entity,
    string name,
    string prototypeId,
    int stackCount)
{
    public readonly NetEntity Entity = entity;
    public readonly string Name = name;
    public readonly string PrototypeId = prototypeId;

    public readonly int StackCount = stackCount;
}

/// <summary>
/// Estimated output for display in the center panel.
/// Aggregates all input items by output resource type.
/// </summary>
[Serializable, NetSerializable]
public readonly struct CFRecyclerEstimatedOutput(
    string prototypeId,
    string name,
    float expectedCount,
    int guaranteedCount,
    int maxCount)
{
    public readonly string PrototypeId = prototypeId;
    public readonly string Name = name;

    public readonly float ExpectedCount = expectedCount;

    public readonly int GuaranteedCount = guaranteedCount;

    public readonly int MaxCount = maxCount;
}

#endregion
