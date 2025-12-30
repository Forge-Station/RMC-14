using Content.Shared.FixedPoint;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Crafting.UI;

[Serializable, NetSerializable]
public enum CFSmeltingFurnaceUiKey : byte
{
    Key
}

#region Messages

[Serializable, NetSerializable]
public sealed class CFSmeltingToggleMessage : BoundUserInterfaceMessage
{
}

[Serializable, NetSerializable]
public sealed class CFSmeltingInsertInputMessage : BoundUserInterfaceMessage
{
}

[Serializable, NetSerializable]
public sealed class CFSmeltingInsertFuelMessage : BoundUserInterfaceMessage
{
}

[Serializable, NetSerializable]
public sealed class CFSmeltingRemoveInputMessage(NetEntity entity) : BoundUserInterfaceMessage
{
    public readonly NetEntity TargetEntity = entity;
}

[Serializable, NetSerializable]
public sealed class CFSmeltingRemoveFuelMessage(NetEntity entity) : BoundUserInterfaceMessage
{
    public readonly NetEntity TargetEntity = entity;
}

[Serializable, NetSerializable]
public sealed class CFSmeltingCastMessage(string recipeId) : BoundUserInterfaceMessage
{
    public readonly string RecipeId = recipeId;
}

[Serializable, NetSerializable]
public sealed class CFSmeltingSelectRecipeMessage(string? recipeId) : BoundUserInterfaceMessage
{
    public readonly string? RecipeId = recipeId;
}

#endregion

#region State

[Serializable, NetSerializable]
public sealed class CFSmeltingFurnaceUiState(
    NetEntity furnace,
    float currentTemperature,
    float maxTemperature,
    bool isLit,
    bool isCasting,
    float solidFuelTimeRemaining,
    FixedPoint2 liquidFuelAmount,
    FixedPoint2 crucibleVolume,
    FixedPoint2 crucibleMaxVolume,
    List<CFSmeltingInputEntry> inputItems,
    List<CFSmeltingFuelEntry> fuelItems,
    List<CFSmeltingCrucibleEntry> crucibleContents,
    List<CFSmeltingRecipeEntry> availableRecipes,
    string? selectedRecipeId)
    : BoundUserInterfaceState
{
    public NetEntity Furnace { get; } = furnace;

    public float CurrentTemperature { get; } = currentTemperature;

    public float MaxTemperature { get; } = maxTemperature;

    public bool IsLit { get; } = isLit;

    public bool IsCasting { get; } = isCasting;

    public float SolidFuelTimeRemaining { get; } = solidFuelTimeRemaining;

    public FixedPoint2 LiquidFuelAmount { get; } = liquidFuelAmount;

    public FixedPoint2 CrucibleVolume { get; } = crucibleVolume;

    public FixedPoint2 CrucibleMaxVolume { get; } = crucibleMaxVolume;

    public List<CFSmeltingInputEntry> InputItems { get; } = inputItems;

    public List<CFSmeltingFuelEntry> FuelItems { get; } = fuelItems;

    public List<CFSmeltingCrucibleEntry> CrucibleContents { get; } = crucibleContents;

    public List<CFSmeltingRecipeEntry> AvailableRecipes { get; } = availableRecipes;

    public string? SelectedRecipeId { get; } = selectedRecipeId;
}

[Serializable, NetSerializable]
public readonly struct CFSmeltingInputEntry(
    NetEntity entity,
    string name,
    string prototypeId,
    int stackCount,
    List<CFSmeltingReagentPreview> reagentContents)
{
    public readonly NetEntity Entity = entity;
    public readonly string Name = name;
    public readonly string PrototypeId = prototypeId;
    public readonly int StackCount = stackCount;

    public readonly List<CFSmeltingReagentPreview> ReagentContents = reagentContents;
}

[Serializable, NetSerializable]
public readonly struct CFSmeltingReagentPreview(
    string reagentId,
    string name,
    FixedPoint2 amount)
{
    public readonly string ReagentId = reagentId;
    public readonly string Name = name;
    public readonly FixedPoint2 Amount = amount;
}

[Serializable, NetSerializable]
public readonly struct CFSmeltingFuelEntry(
    NetEntity entity,
    string name,
    string prototypeId,
    int stackCount,
    float burnTime)
{
    public readonly NetEntity Entity = entity;
    public readonly string Name = name;
    public readonly string PrototypeId = prototypeId;
    public readonly int StackCount = stackCount;

    public readonly float BurnTime = burnTime;
}

[Serializable, NetSerializable]
public readonly struct CFSmeltingCrucibleEntry(
    string reagentId,
    string name,
    FixedPoint2 amount,
    float? meltingPoint,
    bool isMolten)
{
    public readonly string ReagentId = reagentId;
    public readonly string Name = name;
    public readonly FixedPoint2 Amount = amount;

    public readonly float? MeltingPoint = meltingPoint;

    public readonly bool IsMolten = isMolten;
}

[Serializable, NetSerializable]
public readonly struct CFSmeltingRecipeReagentDisplay(
    string name,
    FixedPoint2 requiredAmount)
{
    public readonly string Name = name;
    public readonly FixedPoint2 RequiredAmount = requiredAmount;
}

[Serializable, NetSerializable]
public readonly struct CFSmeltingRecipeEntry(
    string recipeId,
    string name,
    string? description,
    string resultPrototypeId,
    int resultCount,
    bool canCast,
    string? unavailableReason,
    List<CFSmeltingRecipeReagentDisplay> requiredReagents)
{
    public readonly string RecipeId = recipeId;
    public readonly string Name = name;

    public readonly string? Description = description;

    public readonly string ResultPrototypeId = resultPrototypeId;
    public readonly int ResultCount = resultCount;

    public readonly bool CanCast = canCast;

    public readonly string? UnavailableReason = unavailableReason;

    public readonly List<CFSmeltingRecipeReagentDisplay> RequiredReagents = requiredReagents;
}

#endregion
