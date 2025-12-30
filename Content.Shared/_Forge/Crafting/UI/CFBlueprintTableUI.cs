using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Crafting.UI;

[Serializable, NetSerializable]
public enum CFBlueprintTableUiKey : byte
{
    Key
}

[Serializable, NetSerializable]
public enum CFBlueprintTableOperation : byte
{
    Restore,
    Copy,
    Study,
    Repair
}

[Serializable, NetSerializable]
public enum CFBlueprintTableSlotKind : byte
{
    None,
    Blueprint,
    Item
}

#region Messages

[Serializable, NetSerializable]
public sealed class CFBlueprintTableSelectOperationMessage(CFBlueprintTableOperation operation)
    : BoundUserInterfaceMessage
{
    public readonly CFBlueprintTableOperation Operation = operation;
}

[Serializable, NetSerializable]
public sealed class CFBlueprintTableExecuteOperationMessage(CFBlueprintTableOperation operation)
    : BoundUserInterfaceMessage
{
    public readonly CFBlueprintTableOperation Operation = operation;
}

[Serializable, NetSerializable]
public sealed class CFBlueprintTableInsertMessage(bool intoStorage) : BoundUserInterfaceMessage
{
    public readonly bool IntoStorage = intoStorage;
}

[Serializable, NetSerializable]
public sealed class CFBlueprintTableRemoveMessage(NetEntity entity, bool fromStorage) : BoundUserInterfaceMessage
{
    public readonly NetEntity TargetEntity = entity;
    public readonly bool FromStorage = fromStorage;
}

#endregion

#region State

[Serializable, NetSerializable]
public sealed class CFBlueprintTableUiState(
    NetEntity table,
    NetEntity? slotEntity,
    CFBlueprintTableSlotKind slotKind,
    List<CFWorkbenchStoredEntry> storageItems,
    CFBlueprintTableOperation selectedOperation,
    List<CFRequirementProgress> selectedOperationRequirements,
    Dictionary<CFBlueprintTableOperation, bool> operationAvailability,
    bool isOperationInProgress = false,
    string blueprintRecipeId = "",
    int blueprintUsesRemaining = 0,
    int blueprintMaxUses = 0,
    int blueprintGeneration = 0,
    float studyChance = 0f)
    : BoundUserInterfaceState
{
    public readonly NetEntity Table = table;
    public readonly NetEntity? SlotEntity = slotEntity;
    public readonly CFBlueprintTableSlotKind SlotKind = slotKind;
    public readonly List<CFWorkbenchStoredEntry> StorageItems = storageItems;

    public readonly CFBlueprintTableOperation SelectedOperation = selectedOperation;
    public readonly List<CFRequirementProgress> SelectedOperationRequirements = selectedOperationRequirements;
    public readonly Dictionary<CFBlueprintTableOperation, bool> OperationAvailability = operationAvailability;
    public readonly bool IsOperationInProgress = isOperationInProgress;

    public readonly string BlueprintRecipeId = blueprintRecipeId;
    public readonly int BlueprintUsesRemaining = blueprintUsesRemaining;
    public readonly int BlueprintMaxUses = blueprintMaxUses;
    public readonly int BlueprintGeneration = blueprintGeneration;

    public readonly float StudyChance = studyChance;
}

#endregion
