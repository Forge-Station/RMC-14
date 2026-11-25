# Developer Guides

This section contains step-by-step tutorials for content creators and developers working with the Forge Crafting System.

## 1. How to Add a New Recipe

Adding a recipe involves creating a `CFCraftingPrototype`.

### Step 1: Create the Recipe YAML
Create a new file in `Resources/Prototypes/Recipes/YourCategory/your_recipe.yml` (or similar path).

```yaml
- type: CFCraftingRecipe
  id: ForgeWeaponSword
  result: WeaponSword
  category: Weapons
  craftTime: 5
  priority: 10
  requirements:
  - type: CFStackResource
    stack: Steel
    count: 5
  - type: CFToolRequirement
    toolProtoId: Welder
  conditions:
  - type: CFWelderEyeProtectionCondition
```

### Step 2: (Optional) Create a Blueprint
If you want the recipe to be unlockable, you need a blueprint item.

```yaml
- type: entity
  id: BlueprintSword
  parent: BaseBlueprint
  name: sword blueprint
  components:
  - type: CFBlueprint
    blueprint: ForgeWeaponSword # Must match recipe ID
    maxUses: 5
```

### Step 3: Link Recipe to Blueprint
Update your recipe to require the blueprint.

```yaml
- type: CFCraftingRecipe
  id: ForgeWeaponSword
  # ... other fields
  recipeItem: BlueprintSword
```

## 2. Creating a Custom Workbench

To create a new type of workbench (e.g., "Advanced Forge"):

1.  **Define the Entity:** Create an entity prototype inheriting from `BaseStructure`.
2.  **Add `CFWorkbenchComponent`:**

```yaml
- type: entity
  id: ForgeAdvanced
  parent: BaseStructure
  components:
  - type: CFWorkbench
    craftSpeed: 1.5
    storageContainerId: "cf_storage"
    recipesContainerId: "cf_recipes"
    # Optional: Preload specific recipes that can't be removed
    builtinBlueprints:
    - BlueprintSword
  - type: ContainerContainer
    containers:
      cf_storage: !type:Container
      cf_recipes: !type:Container
```

## 3. Creating a Recyclable Item

To make an item recyclable in the `CFRecyclerWorkbench`:

Add the `CFRecyclableComponent` to the item's prototype.

```yaml
- type: entity
  id: MyScrapItem
  components:
  - type: CFRecyclable
    outputs:
    - protoId: SteelSheet
      count: 1
      chance: 0.8 # 80% chance
    - protoId: GlassShard
      count: 2
      chance: 0.5
```

## Troubleshooting

### Recipe not showing in list?
1.  **Check Blueprint:** Is the correct blueprint in the `recipesContainerId` of the workbench?
2.  **Check Category:** Does the `category` field match a valid `CFRecipeCategoryPrototype`?
3.  **Check Whitelists:** Does the workbench have a `RecipeWhitelist` that excludes your blueprint?

### "Access Denied" when crafting?
1.  **Check Jobs:** Does the recipe have `AvailableJobs`? If so, are you playing that job?
2.  **Check Workbench:** Does the recipe have `RequiredWorkbench` set?
3.  **Mind:** Are you in a valid body with a Mind? (Monkey polymorphs etc. might block access).

### Disassembly not working?
1.  **Check Chance:** Is `DisassembleChance` > 0 in the recipe?
2.  **Check Tracking:** Was the item spawned by an admin? If so, it lacks `CFCraftedFromRecipeComponent`. The system will try to guess the recipe, but only if the mapping is unique (1 recipe = 1 result). If multiple recipes produce "Sword", the system won't know which one to reverse.
