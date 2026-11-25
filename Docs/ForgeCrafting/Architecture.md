# System Architecture

This document outlines the technical design of the Forge Crafting System, covering the interaction between Client, Server, and Shared code.

## High-Level Data Flow

The system follows the standard RobustToolbox `BUI` (Bound User Interface) pattern. The Server is the source of truth, managing inventory and logic, while the Client renders the UI based on the state sent by the Server.

```mermaid
sequenceDiagram
    participant User
    participant ClientUI as Client (UI)
    participant SharedBUI as Shared (BUI)
    participant ServerSys as Server (System)

    User->>ClientUI: Opens Workbench
    ClientUI->>ServerSys: Request UI Open
    ServerSys->>ClientUI: Send CFWorkbenchUiState (Recipes, Storage)
    
    User->>ClientUI: Selects Recipe
    ClientUI->>ServerSys: CFWorkbenchSelectRecipeMessage
    ServerSys->>ClientUI: Update State (Show Requirements)

    User->>ClientUI: Clicks "Craft"
    ClientUI->>ServerSys: CFWorkbenchCraftMessage
    
    rect rgb(20, 20, 20)
        note right of ServerSys: Validation Logic
        ServerSys->>ServerSys: Check Access (Job, Faction)
        ServerSys->>ServerSys: Check Blueprints (Uses)
        ServerSys->>ServerSys: Check Requirements (Materials)
    end

    ServerSys->>User: Start DoAfter (ProgressBar)
    
    alt DoAfter Successful
        ServerSys->>ServerSys: ExecuteCraft()
        ServerSys->>ServerSys: Consume Materials
        ServerSys->>ServerSys: Spawn Result
        ServerSys->>ClientUI: Send Updated State
    else DoAfter Cancelled
        ServerSys->>User: Stop
    end
```

## Crafting Lifecycle

The core logic resides in `CFWorkbenchSystem.cs`.

### 1. Validation (`CanCraft`)
Before any action starts, the server validates:
1.  **Workbench Access:** Is the workbench allowed to craft this?
2.  **Recipe Book:** Is a valid blueprint present? Does it have uses remaining?
3.  **User Access:** Does the user have the right Job/Department? Are they incapacitated?
4.  **Requirements:** Are enough materials in the `StorageContainerId`?

### 2. Execution Phase (`StartCraft`)
If validation passes:
1.  A `DoAfter` is started with the duration: `Recipe.CraftTime / Workbench.CraftSpeed`.
2.  **Pre-Check Conditions:** "Start Phase" conditions are checked (e.g., is the tool lit?).
3.  **Audio:** Crafting sound plays.

### 3. Completion (`OnCraftFinished`)
When the timer completes:
1.  **Re-Validation:** Everything is checked *again* to ensure materials weren't removed during the wait.
2.  **Condition Effects:** "Finish Phase" conditions trigger (e.g., eye damage if no goggles).
3.  **Consumption:** `CFCraftRequirement.PostCraft` is called to remove items/reagents.
4.  **Production:** The result entity is spawned.
    - If storage has space, it goes into storage.
    - Otherwise, it drops on the floor.
5.  **Tracking:** The result gets `CFCraftedFromRecipeComponent` linking it to the recipe (used for disassembly).
6.  **Blueprint:** Use count is decremented.

## Class Structure

```mermaid
classDiagram
    class CFWorkbenchComponent {
        +string StorageContainerId
        +string RecipesContainerId
        +float CraftSpeed
        +List~EntProtoId~ BuiltinBlueprints
    }

    class CFCraftingPrototype {
        +List~CFCraftRequirement~ Requirements
        +List~CFCraftCondition~ Conditions
        +EntProtoId Result
        +float CraftTime
    }

    class CFBlueprintComponent {
        +ProtoId~CFCraftingPrototype~ Blueprint
        +int UsesRemaining
        +bool InfiniteUses
    }

    class CFWorkbenchSystem {
        +CanCraft()
        +StartCraft()
        +ExecuteCraft()
    }

    CFWorkbenchComponent --> CFWorkbenchSystem : Managed By
    CFCraftingPrototype --> CFWorkbenchSystem : Read By
    CFBlueprintComponent --> CFWorkbenchSystem : Consumed By
```

## Network Messages (`CFWorkbenchUI.cs`)

| Message | Direction | Purpose |
| :--- | :--- | :--- |
| `CFWorkbenchCraftMessage` | Client -> Server | Request to start crafting a recipe. |
| `CFWorkbenchSelectRecipeMessage` | Client -> Server | Tell server which recipe we are looking at (optimizes state). |
| `CFWorkbenchInsertMessage` | Client -> Server | Move held item into workbench. |
| `CFWorkbenchRemoveMessage` | Client -> Server | Take item out of workbench. |
| `CFWorkbenchDisassembleMessage` | Client -> Server | Request to recycle an item. |
