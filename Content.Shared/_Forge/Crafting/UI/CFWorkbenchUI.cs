using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Crafting.UI;

[Serializable, NetSerializable]
public enum CFWorkbenchUiKey : byte
{
    Key
}

#region Messages

[Serializable, NetSerializable]
public sealed class CFWorkbenchCraftMessage(ProtoId<CFCraftingPrototype> recipe)
    : BoundUserInterfaceMessage
{
    public readonly ProtoId<CFCraftingPrototype> Recipe = recipe;
}

[Serializable, NetSerializable]
public sealed class CFWorkbenchSelectRecipeMessage(ProtoId<CFCraftingPrototype> recipe)
    : BoundUserInterfaceMessage
{
    public readonly ProtoId<CFCraftingPrototype> Recipe = recipe;
}

[Serializable, NetSerializable]
public sealed class CFWorkbenchDisassembleMessage(ProtoId<CFCraftingPrototype> recipe, NetEntity targetEntity)
    : BoundUserInterfaceMessage
{
    public readonly ProtoId<CFCraftingPrototype> Recipe = recipe;
    public readonly NetEntity TargetEntity = targetEntity;
}

[Serializable, NetSerializable]
public sealed class CFWorkbenchInsertMessage(bool intoRecipes) : BoundUserInterfaceMessage
{
    public readonly bool IntoRecipes = intoRecipes;
}

[Serializable, NetSerializable]
public sealed class CFWorkbenchRemoveMessage(NetEntity entity, bool fromRecipes) : BoundUserInterfaceMessage
{
    public readonly NetEntity TargetEntity = entity;
    public readonly bool FromRecipes = fromRecipes;
}

#endregion

#region State

[Serializable, NetSerializable]
public sealed class CFWorkbenchUiState(
    List<CFWorkbenchRecipeEntry> recipes,
    List<CFWorkbenchDisassembleEntry> disassembleItems,
    List<CFWorkbenchStoredEntry> storageItems,
    List<CFWorkbenchStoredEntry> recipeItems,
    NetEntity workbenchEntity,
    ProtoId<CFCraftingPrototype>? selectedRecipeId = null,
    List<CFRequirementProgress>? selectedRecipeRequirementProgress = null,
    CFRecipeAccessBlockers selectedRecipeAccessBlockers = CFRecipeAccessBlockers.None,
    bool isOperationInProgress = false)
    : BoundUserInterfaceState
{
    public readonly List<CFWorkbenchRecipeEntry> Recipes = recipes;

    public readonly List<CFWorkbenchDisassembleEntry> DisassembleItems = disassembleItems;

    public readonly List<CFWorkbenchStoredEntry> StorageItems = storageItems;

    public readonly List<CFWorkbenchStoredEntry> RecipeItems = recipeItems;

    public readonly NetEntity WorkbenchEntity = workbenchEntity;

    public readonly ProtoId<CFCraftingPrototype>? SelectedRecipeId = selectedRecipeId;

    public readonly List<CFRequirementProgress> SelectedRecipeRequirementProgress =
        selectedRecipeRequirementProgress ?? new List<CFRequirementProgress>();

    public readonly CFRecipeAccessBlockers SelectedRecipeAccessBlockers = selectedRecipeAccessBlockers;

    public readonly bool IsOperationInProgress = isOperationInProgress;
}

[Flags]
[Serializable, NetSerializable]
public enum CFRecipeAccessBlockers : byte
{
    None = 0,
    Incapacitated = 1 << 0,
    MissingMind = 1 << 1,
    Department = 1 << 2,
    Job = 1 << 3,
}

[Serializable, NetSerializable]
public readonly struct CFWorkbenchRecipeEntry(ProtoId<CFCraftingPrototype> protoId, bool craftable) : IEquatable<CFWorkbenchRecipeEntry>
{
    public readonly ProtoId<CFCraftingPrototype> ProtoId = protoId;

    public readonly bool Craftable = craftable;

    public bool Equals(CFWorkbenchRecipeEntry other)
    {
        return ProtoId.Equals(other.ProtoId) && Craftable == other.Craftable;
    }

    public override bool Equals(object? obj)
    {
        return obj is CFWorkbenchRecipeEntry other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(ProtoId, Craftable);
    }
}

[Serializable, NetSerializable]
public readonly struct CFRequirementProgress(int requirementIndex, FixedPoint2 available, FixedPoint2 required)
    : IEquatable<CFRequirementProgress>
{
    public readonly int RequirementIndex = requirementIndex;

    public readonly FixedPoint2 Available = available;

    public readonly FixedPoint2 Required = required;

    public bool Equals(CFRequirementProgress other)
    {
        return RequirementIndex == other.RequirementIndex &&
               Available == other.Available &&
               Required == other.Required;
    }

    public override bool Equals(object? obj)
    {
        return obj is CFRequirementProgress other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(RequirementIndex, Available, Required);
    }
}

[Serializable, NetSerializable]
public readonly struct CFWorkbenchDisassembleEntry(NetEntity entity, ProtoId<CFCraftingPrototype> recipe, string name)
{
    public readonly NetEntity Entity = entity;

    public readonly ProtoId<CFCraftingPrototype> Recipe = recipe;

    public readonly string Name = name;
}

[Serializable, NetSerializable]
public readonly struct CFWorkbenchStoredEntry(
    NetEntity entity,
    string name,
    string prototypeId,
    int stackCount,
    string blueprintRecipeId,
    int blueprintUsesRemaining,
    int blueprintMaxUses,
    bool canRemove)
{
    public readonly NetEntity Entity = entity;
    public readonly string Name = name;
    public readonly string PrototypeId = prototypeId;

    public readonly int StackCount = stackCount;

    public readonly string BlueprintRecipeId = blueprintRecipeId;

    public readonly int BlueprintUsesRemaining = blueprintUsesRemaining;

    public readonly int BlueprintMaxUses = blueprintMaxUses;

    public readonly bool CanRemove = canRemove;
}

#endregion
