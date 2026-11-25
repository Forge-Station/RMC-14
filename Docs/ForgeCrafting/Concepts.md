# Core Concepts

The Forge Crafting System relies on a few distinct concepts that work together to provide a deep and extensible crafting experience.

## 1. Recipes (`CFCraftingPrototype`)
A Recipe defines **what** can be made, **how** it is made, and **who** can make it.

Each recipe is a data-driven prototype (YAML) that specifies:
- **Result:** The entity that is created (e.g., `Sword`).
- **Requirements:** What is consumed (e.g., `Steel Sheet x2`).
- **Conditions:** What environment is needed (e.g., `Welding Goggles`, `Anchorable Surface`).
- **Time:** How long the operation takes (modified by workbench speed).
- **Access:** Restrictions based on Job, Department, or specific Workbench type.

Recipes are not learned by the player character (mob). Instead, they are unlocked via **Blueprints** placed in the Workbench.

## 2. Blueprints (`CFBlueprintComponent`)
Recipes are often "hidden" until a valid **Blueprint** is present. This mimics a "Recipe Book" mechanic.

- **The Recipe Book:** Each Workbench has a dedicated container for Blueprints.
- **Unlocking:** When a Blueprint is inserted, the corresponding Recipe becomes visible in the UI.
- **Uses:** Blueprints can be:
    - **Infinite:** Never consumed (e.g., builtin manuals).
    - **Limited:** Has a max number of uses (charges). Each craft consumes 1 charge.
    - **Locked:** Some workbenches come with "Built-in" blueprints that cannot be removed.

## 3. The Workbench (`CFWorkbenchComponent`)
The physical entity where crafting happens.

- **Storage:** Contains ingredients. Items must be inserted into the workbench to be used.
- **Recipe Book:** Contains blueprints.
- **Craft Speed:** A multiplier (default 1.0) that affects how fast crafting completes.
- **Restrictions:** Workbenches can whitelist which items or blueprints they accept.

## 4. Requirements vs. Conditions
The system distinguishes between "hard" costs and "soft" checks.

### Requirements (`CFCraftRequirement`)
*   **Must be met to start crafting.**
*   **Consumed on completion.**
*   Examples:
    - `CFStackResource`: Consumes N amount of a stack (e.g., 5 Steel).
    - `CFProtoIdResource`: Consumes specific entity prototypes.
    - `CFSolutionResource`: Consumes liquid reagents from a beaker.

### Conditions (`CFCraftCondition`)
*   **Checked at start and finish.**
*   **Not consumed.**
*   Can trigger "side effects" on failure (like damage) instead of just blocking the craft.
*   Examples:
    - `CFWelderEyeProtectionCondition`: Checks if the user is wearing eye protection. If not, they get blinded.
    - `CFToolRequirement`: (Actually a requirement but acts like a condition) Checks if a tool is present but doesn't consume it.

## 5. Disassembly (Recycling)
The system supports reverse-crafting.

- **Automatic:** If `DisassembleChance` > 0 in a recipe, the result can be put back into the workbench.
- **Chance:** Each ingredient has a chance to be recovered.
- **Logic:** The system tracks which recipe created an item via `CFCraftedFromRecipeComponent`. If an item wasn't crafted (spawned by admin/map), the system tries to guess the recipe based on the item's prototype.
