# Blueprint & Recycling Systems

This document covers the advanced mechanics of blueprint management (`CFBlueprintTable`) and item recycling (`CFRecyclerWorkbench`).

## The Blueprint Table (`CFBlueprintTableComponent`)

The Blueprint Table is a specialized workstation used to manage blueprints. Unlike the standard workbench, it has a dedicated "Slot" for the target item and a "Storage" for materials.

### Operations

Operations are defined in `CFBlueprintOperationPrototype` and handled by `CFBlueprintTableSystem`.

| Operation | Purpose | Requirements (Example) | Logic |
| :--- | :--- | :--- | :--- |
| **Restore** | Adds 1 use to a blueprint. | `Paper x2`, `Ink x1` | Cannot exceed `MaxUses`. Cannot restore "Infinite" blueprints. |
| **Repair** | Fixes a broken (0 uses) blueprint to 1 use. | `Tape x1` | Only works if uses == 0. |
| **Copy** | Creates a duplicate blueprint. | `Paper x5` | Increases `Generation` by 1. Source loses 1 use. |
| **Study** | Creates a random blueprint from a "Source". | `Magnifying Glass` (Tool) | Uses `CFBlueprintStudySourceComponent`. |

### Blueprint Generations
Blueprints have a "Generation" counter to prevent infinite chaining.
- **Gen 0:** Original. Can be copied.
- **Gen 1:** Copy. Can be copied.
- **Gen 2:** Copy of a copy.
- **Gen 3:** Faded copy. **Cannot be copied or restored.** Max Uses is usually capped at 1.

### Study Mechanics
Players can insert "Study Sources" (like a `DamagedManual`) into the table.
- **Logic:** `CFBlueprintTableSystem` picks a random prototype from `StudyBlueprints` list.
- **Result:** A fresh Gen 1 blueprint is spawned.
- **Chance:** Controlled by `StudyBaseChance` on the table component.

---

## The Recycler Workbench (`CFRecyclerWorkbenchComponent`)

A specialized machine for breaking down items into raw materials. This is distinct from the "Disassemble" button on a standard Workbench.

### Workflow
1.  **Input:** User inserts items into the `InputContainer`.
2.  **Estimation:** UI calculates potential outputs based on `CFRecyclableComponent`.
3.  **Process:** User clicks "Recycle All".
4.  **DoAfter:** A progress bar runs (Time = Base + (PerItem * Count)).
5.  **Output:** Materials appear in the `OutputContainer`.

### Recyclable Component (`CFRecyclableComponent`)
Items must have this component to be processed.

```yaml
- type: CFRecyclable
  outputs:
  - protoId: SteelSheet
    count: 1
    chance: 1.0
  - protoId: Screws
    count: 2
    chance: 0.5 # 50% chance per input item
```

### Key Differences from Workbench Disassembly
| Feature | Standard Workbench | Recycler Workbench |
| :--- | :--- | :--- |
| **Target** | Items crafted from recipes. | Any item with `CFRecyclableComponent`. |
| **Logic** | Reverses a specific `CFCraftingPrototype`. | Uses explicit `CFRecyclable` output list. |
| **Batching** | One at a time. | Batch processes entire input buffer. |
| **Loss** | Defined by `DisassembleChance` in recipe. | Defined by per-output `Chance`. |
