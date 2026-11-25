# Continuous Smelting System Implementation Plan

## Overview
Replace the current "Smelt All" instant-batch mechanic with a continuous smelting system where items smelt gradually while the furnace is hot enough.

## Key Design Decisions (User-Approved)
- **Continuous Smelting**: Reagents transfer gradually at X units/second while furnace temp >= item's MinimumSmeltTemperature
- **Fuel affects temperature only**: Not smelting speed (keeps things simple and balanced)
- **Stack decreases visually**: Stack count (30→29→28...) decreases as items are smelted, not all at once
- **Sequential processing**: Items smelt one by one (first stack completely, then second, etc.)

## Implementation Steps

### Step 1: Add Smelting Rate to CFSmeltingFurnaceComponent ✅ Выполнено
**File**: `Content.Shared/_Forge/Crafting/Components/CFSmeltingFurnaceComponent.cs`

Add new field:
```csharp
/// <summary>
/// Rate at which reagents are transferred from smelting items to crucible (units per second).
/// </summary>
[DataField]
public float SmeltRatePerSecond = 5f;
```

### Step 2: Remove "Smelt All" Button Logic ✅ Выполнено
**File**: `Content.Server/_Forge/Crafting/CFSmeltingFurnaceSystem.cs`

- Remove `OnSmeltAll` handler and `CFSmeltingSmeltAllMessage` subscription
- Remove `FinishSmelting` method (no longer needed for batch processing)
- Remove `IsSmelting` state tracking (continuous process doesn't have discrete start/end)

### Step 3: Add ProcessContinuousSmelting Method ✅ Выполнено
**File**: `Content.Server/_Forge/Crafting/CFSmeltingFurnaceSystem.cs`

Create new method called in Update loop. **Key: Stack count decreases visually!**

```csharp
private void ProcessContinuousSmelting(Entity<CFSmeltingFurnaceComponent> ent, float deltaTime)
{
    // Only process if furnace is above ambient temp + buffer
    if (ent.Comp.CurrentTemperature <= ent.Comp.AmbientTemperature + 10f)
        return;

    if (!_container.TryGetContainer(ent, ent.Comp.InputContainerId, out var inputContainer))
        return;
    if (!_solution.TryGetSolution(ent.Owner, ent.Comp.CrucibleSolutionId, out var crucibleSol))
        return;

    var crucible = crucibleSol.Value.Comp.Solution;
    if (crucible.AvailableVolume <= 0)
        return; // Crucible full

    var rateThisTick = FixedPoint2.New(ent.Comp.SmeltRatePerSecond * deltaTime);
    var remainingRate = rateThisTick;
    var itemsToDelete = new List<EntityUid>();

    foreach (var item in inputContainer.ContainedEntities.ToList())
    {
        if (remainingRate <= 0)
            break;

        if (!TryComp<CFSmeltableComponent>(item, out var smeltable))
            continue;

        // Check temp requirement
        if (smeltable.MinimumSmeltTemperature > 0 &&
            ent.Comp.CurrentTemperature < smeltable.MinimumSmeltTemperature)
            continue;

        // Get solution first to read volumePerItem
        if (!_solution.TryGetSolution(item, smeltable.SolutionName, out var itemSol))
            continue;

        var soln = itemSol.Value.Comp.Solution;
        if (soln.Volume <= 0)
        {
            if (smeltable.ConsumeOnSmelt)
                itemsToDelete.Add(item);
            continue;
        }

        var stackCount = TryComp<StackComponent>(item, out var stack) ? stack.Count : 1;
        var volumePerItem = (float)soln.Volume; // Read directly from solution (e.g., 10u)
        var totalVolume = volumePerItem * stackCount; // e.g., 10u × 30 = 300u

        // How much can we transfer this tick?
        var canTransfer = FixedPoint2.Min(remainingRate, FixedPoint2.New(totalVolume), crucible.AvailableVolume);
        if (canTransfer <= 0)
            continue;

        // Create scaled solution to add to crucible
        var scaledSolution = soln.Clone();
        var scale = (float)canTransfer / volumePerItem * smeltable.RecoveryRate;
        scaledSolution.ScaleSolution(scale);
        _solution.TryAddSolution(crucibleSol.Value, scaledSolution);

        remainingRate -= canTransfer;

        // Calculate new stack count
        var remainingVolume = totalVolume - (float)canTransfer;
        var newStackCount = (int)MathF.Ceiling(remainingVolume / volumePerItem);

        if (newStackCount <= 0)
        {
            if (smeltable.ConsumeOnSmelt)
                itemsToDelete.Add(item);
        }
        else if (stack != null && newStackCount != stackCount)
        {
            _stack.SetCount(item, newStackCount, stack);
        }
    }

    foreach (var item in itemsToDelete)
        QueueDel(item);
}
```

**Logic explanation:**
1. Read `volumePerItem` directly from `solution.Volume` (e.g., 10u from prototype)
2. Calculate `totalVolume = volumePerItem × stackCount` (e.g., 10u × 30 = 300u)
3. Transfer up to `SmeltRatePerSecond × deltaTime` units to crucible
4. Calculate `newStackCount = ceil(remainingVolume / volumePerItem)`
5. Update stack count visually via `_stack.SetCount()` (30→29→28...)
6. When count reaches 0, delete entity

### Step 4: Call ProcessContinuousSmelting in Update Loop ✅ Выполнено
**File**: `Content.Server/_Forge/Crafting/CFSmeltingFurnaceSystem.cs`

In the active furnace loop (after temperature updates), add:
```csharp
// Process continuous smelting
ProcessContinuousSmelting((uid, comp), deltaTime);
```

### Step 5: Update UI - Remove "Smelt All" Button ✅ Выполнено
**File**: `Content.Client/_Forge/Crafting/UI/CFSmeltingFurnaceWindow.xaml`

- Remove or hide the "Smelt All" button
- Optionally add a status indicator showing "Smelting..." when items are actively melting

**File**: `Content.Shared/_Forge/Crafting/UI/CFSmeltingFurnaceMessages.cs`

- Remove `CFSmeltingSmeltAllMessage` class

### Step 6: Update CFSmeltingFurnaceComponent State ✅ Выполнено
**File**: `Content.Shared/_Forge/Crafting/Components/CFSmeltingFurnaceComponent.cs`

- Remove or deprecate `IsSmelting` field (no longer discrete batch)
- Remove `SmeltTimePerItem` field (no longer batch-based)

### Step 7: Update Localization (Optional) ✅ Выполнено
**File**: `Resources/Locale/en-US/_Forge/crafting.ftl`

Add status messages:
```ftl
cf-furnace-smelting-active = Smelting in progress...
cf-furnace-too-cold-to-smelt = Too cold to smelt items
```

## Files to Modify
1. `Content.Shared/_Forge/Crafting/Components/CFSmeltingFurnaceComponent.cs` - Add SmeltRatePerSecond, remove IsSmelting/SmeltTimePerItem
2. `Content.Server/_Forge/Crafting/CFSmeltingFurnaceSystem.cs` - Main logic changes (remove OnSmeltAll, add ProcessContinuousSmelting)
3. `Content.Client/_Forge/Crafting/UI/CFSmeltingFurnaceWindow.xaml` - Remove "Smelt All" button
4. `Content.Client/_Forge/Crafting/UI/CFSmeltingFurnaceWindow.xaml.cs` - Remove button handler
5. `Content.Shared/_Forge/Crafting/UI/CFSmeltingFurnaceMessages.cs` - Remove SmeltAllMessage

**No prototype changes needed** - volumePerItem is read from existing `solution.Volume`

## User Experience

### Example: Stack of 30 gold shavings (10u each)

```
Time:   0s → 2s → 4s → 6s → ... → 60s
Stack:  30 → 29 → 28 → 27 → ... → 0 (deleted)
Crucible: 0u → 10u → 20u → 30u → ... → 300u
```

### Multiple items in furnace (sequential processing)
```
┌─────────────────────────────────────────────────────┐
│  Input Container (processing order →)               │
│  [Gold ×30] [Gold ×30] [Gold ×30] [Pt ×1] [Cu ×1]  │
│      ↑                                              │
│   Smelting                                          │
│   now                                               │
└─────────────────────────────────────────────────────┘
          ↓ 5u/sec
┌─────────────────────────────────────────────────────┐
│  Crucible: FalloutAurum 45u [████░░░░░░] 100u max  │
└─────────────────────────────────────────────────────┘
```

## Benefits
- **Balanced gameplay**: Players need to manage furnace timing, can't instantly smelt everything
- **Resource management**: Crucible capacity matters more, players watch reagents fill up
- **Temperature matters**: Different items have different melting points
- **Visual feedback**: Watch stack count decrease and reagents transfer in real-time
- **Simpler code**: No complex batch timer states
