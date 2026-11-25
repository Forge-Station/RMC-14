# Forge Crafting System

Welcome to the documentation for the **Forge Crafting System**. This system provides a comprehensive framework for workbench-based crafting, blueprint management, and item recycling in the game.

## Overview

The Forge Crafting System is designed to be data-driven and flexible, allowing for:
- **Complex Recipes:** Recipes can require items, fluids (solutions), tools, and specific environmental conditions.
- **Progression:** Recipes are gated behind "Blueprints" which must be acquired and placed in the workbench's "Recipe Book".
- **Access Control:** Crafting can be restricted to specific Jobs, Departments, or specific Workbenches.
- **Interactivity:** Uses DoAfters for crafting times and supports UI-based feedback for missing requirements.

## Documentation Sections

### [1. Core Concepts](Concepts.md)
Understand the fundamental building blocks: **Recipes**, **Blueprints**, and **Workbenches**. Start here to understand the gameplay mechanics.

### [2. Architecture](Architecture.md)
Technical deep-dive into the system's design. Includes **Mermaid diagrams** showing the interaction between Client, Server, and Shared code, as well as the crafting lifecycle.

### [3. Blueprint System](Blueprints.md)
Detailed explanation of the **Blueprint Table**, blueprint study, and how the "Recipe Book" mechanic functions.

### [4. Component Reference](Reference.md)
A technical reference for all Components (`CFWorkbenchComponent`), Prototypes (`CFCraftingPrototype`), Requirements, and Conditions available in the system.

### [5. Developer Guides](Guides.md)
Step-by-step tutorials on how to:
- Add a new Recipe.
- Create a new Workbench variant.
- specific crafting requirements.

---

*This documentation is maintained in `Docs/ForgeCrafting/` and corresponds to the code in `Content.*/**/_Forge/Crafting/`.*
