# Forge Crafting System Documentation Plan

## Goal
Create comprehensive, "living" documentation for the Forge Crafting System in `Docs/ForgeCrafting/`. The documentation should allow new developers to understand the architecture, data structures, and workflows without needing to read the source code.

## Structure
The documentation will be split into multiple files to maintain readability and separation of concerns.

### 1. `Index.md`
- **Purpose:** Entry point for the documentation.
- **Content:**
    - High-level overview of the system.
    - Links to sub-sections (Architecture, Guides, Reference).
    - Quick start summary (What is the Forge?).

### 2. `Architecture.md`
- **Purpose:** Technical deep-dive for engineers.
- **Content:**
    - **High-Level Diagram:** Server-Client interaction (System <-> UI <-> BUI).
    - **Workbench Logic:** How `CFWorkbenchComponent` manages storage and recipes.
    - **Crafting Lifecycle:** Flowchart from "User clicks Craft" -> Validation -> DoAfter -> Spawn Result.
    - **Disassembly:** How reverse-crafting works.

### 3. `Concepts.md`
- **Purpose:** Explaining the game mechanics and terminology.
- **Content:**
    - **Recipes:** Anatomy of `CFCraftingPrototype` (Ingredients, Results, Categories).
    - **Blueprints:** The "Recipe Book" mechanic, infinite vs. limited uses, and locking.
    - **Access Control:** Job and Department restrictions.
    - **Requirements vs. Conditions:** Hard blockers (Materials) vs. Soft checks (Eye protection).

### 4. `Blueprints.md`
- **Purpose:** Specific focus on the Blueprint progression system.
- **Content:**
    - `CFBlueprintTable`: How blueprints are created or studied.
    - `CFBlueprintComponent`: Data structure for blueprint items.
    - Blueprint Operations (Merge, Split, Study).

### 5. `Reference.md`
- **Purpose:** Dictionary for Components, Prototypes, and Events.
- **Content:**
    - List of all `CFCraftRequirement` implementations (Stack, ProtoId, Solution, etc.).
    - List of all `CFCraftCondition` implementations.
    - Key Components (`CFWorkbenchComponent`, `CFRecyclerWorkbenchComponent`).

### 6. `Guides.md`
- **Purpose:** Practical tutorials for content creators.
- **Content:**
    - **How to Add a New Recipe:** Step-by-step YAML example.
    - **How to Create a Custom Workbench:** Setting up the entity and components.
    - **Troubleshooting:** Common issues (Recipe not showing up, access denied).

## Execution Milestones

### Milestone 1: Setup & Core Concepts (Immediate)
- [x] Create directory structure `Docs/ForgeCrafting/`.
- [x] Create `Index.md` with navigation.
- [x] Create `Concepts.md` defining Recipes, Blueprints, and Workbenches.

### Milestone 2: Technical Architecture
- [x] Create `Architecture.md`.
- [x] Draft Mermaid.js diagrams for:
    - Crafting Sequence (BUI -> System -> DoAfter).
    - Workbench Container Hierarchy.

### Milestone 3: Reference & Requirements
- [x] Create `Reference.md`.
- [x] Document all Requirement and Condition types found in the codebase.
- [x] Document key components.

### Milestone 4: Blueprints & Advanced Features
- [x] Create `Blueprints.md`.
- [x] Analyze `CFBlueprintTableSystem` (not yet fully read) and document it.
- [x] Document Recycling mechanics (`CFRecyclerWorkbench`).

### Milestone 5: Developer Guides
- [x] Create `Guides.md`.
- [x] Write "Hello World" style recipe tutorial.
- [x] Review and Refine.

## Style Guide
- **Tone:** Professional, clear, and concise.
- **Diagrams:** Use Mermaid.js for all flowcharts and sequence diagrams.
- **Links:** Use relative links `[Link](File.md)`.
- **Code:** Use YAML blocks for prototype examples and C# blocks for logic snippets.

---

## Outcomes & Retrospective
**Status:** Complete
**Date:** 2025-12-26

The Forge Crafting System has been successfully reverse-engineered and documented. All 5 milestones were executed as planned.

### Deliverables
- **Location:** `Docs/ForgeCrafting/`
- **Architecture:** Mapped out Client-Server interaction and the Crafting Lifecycle in `Architecture.md`.
- **Reference:** Documented 5 Requirement types, Condition systems, and key Components in `Reference.md`.
- **Advanced Features:** Explained Blueprint operations and Recycling mechanics in `Blueprints.md`.
- **Guides:** Provided "How-to" examples for creators in `Guides.md`.

The documentation is now a "living" resource, structured to be easily updated as the system evolves.