# CF Crafting System Localization

# Workbench UI
cf-workbench-cant-craft = Cannot craft: missing requirements or access denied
cf-workbench-no-held = You are not holding anything to insert.
cf-workbench-cant-insert-recipe = Cannot insert this item into the recipe book.
cf-workbench-storage-denied = Cannot insert this item here.
cf-workbench-wrong-recipe = This blueprint does not belong in this workbench.
cf-workbench-duplicate-recipe = This recipe is already in the recipe book.
cf-workbench-cant-remove-builtin = This blueprint is built into the workbench.

# Tabs
cf-tab-craft = Craft
cf-tab-disassemble = Disassemble

# Search and filters
cf-search-placeholder = Search recipes...
cf-category-all = All Categories

# Recipe details
cf-requirements-header = Requirements:
cf-tools-header = Tools (not consumed):
cf-conditions-header = Conditions:
cf-recipe-analyzing = Анализ...
cf-craft-button = Craft
cf-disassemble-button = Disassemble

# Disassemble
cf-disassemble-chance = Disassemble chance: [color=orange]{$chance}%[/color]
cf-disassemble-returns = Potential returns:

# Storage/book
cf-storage-header = Resources
cf-recipebook-header = Recipe book
cf-insert-held = Insert held

# Requirements errors
cf-requirement-error-stack = Unknown stack
cf-requirement-error-entity = Unknown entity
cf-requirement-error-material = Unknown material
cf-requirement-error-reagent = Unknown reagent
cf-requirement-error-tool = Unknown tool
cf-requirement-tool-not-consumed = not consumed
cf-condition-welder-eye-protection-title = Eye protection recommended
cf-condition-welder-eye-protection-description = Recommended: wear eye protection (glasses or welding mask) to avoid blindness.
cf-condition-welder-eye-protection-popup = The arc flash blinds you without eye protection!
cf-condition-unknown = Unknown condition

# Access restrictions
cf-access-warning-incapacitated = [color=red]You cannot craft while incapacitated.[/color]
cf-access-warning-missing-mind = [color=red]You do not have a job/department assigned.[/color]
cf-access-warning-jobs = [color=orange]Can only be crafted by jobs:[/color] {$jobs}
cf-access-warning-departments = [color=orange]Can only be crafted by department(s):[/color] {$departments}

# Blueprint examine
cf-blueprint-workbench = [color=yellow]Workbench:[/color]
cf-blueprint-any-workbench = Any workbench
cf-blueprint-available-faction = [color=orange]Available for factions:[/color]
cf-blueprint-available-jobs = [color=orange]Available for jobs:[/color]
cf-blueprint-ingredients = [color=lightblue]Ingredients:[/color]
cf-blueprint-result = [color=green]Result:[/color]
cf-blueprint-generation = [color=lightblue]Generation:[/color] Gen {$gen}
cf-blueprint-uses = [color=yellow]Uses:[/color] {$remaining}/{$max}
cf-blueprint-status-faded = [color=orange]Status:[/color] Faded
cf-blueprint-uses-compact = {$remaining}/{$max}
cf-blueprint-faded-short = Faded

# Light crafting
cf-lightcraft-arrow = [color=green]→[/color]
cf-lightcraft-skins-recipes = [color=lightblue]Can be used to craft:[/color]
cf-lightcraft-skins-recipe-line =  { $ingredient } { $arrow } { $result }

# Recipe categories
cf-cat-weapons = Weapons
cf-cat-armor = Armor
cf-cat-tools = Tools
cf-cat-misc = Miscellaneous
cf-cat-medical = Medical
cf-cat-construction = Construction

# Test recipe categories
cf-cat-test-basic = Test - Basic
cf-cat-test-tools = Test - Tools
cf-cat-test-conditions = Test - Conditions
cf-cat-test-materials = Test - Materials
cf-cat-test-solutions = Test - Solutions

# Recipe fallback
cf-recipe-unknown-name = Unknown recipe

# Blueprint Table
cf-blueprint-table-popup-blocked-generic = Cannot perform operation: requirements not met or invalid item.
cf-blueprint-table-popup-start = Starting operation...
cf-blueprint-table-popup-success-restore = Blueprint restored (+1 use).
cf-blueprint-table-popup-success-repair = Blueprint repaired (1 use).
cf-blueprint-table-popup-success-copy = Created a copy of the blueprint.
cf-blueprint-table-popup-success-study = Successfully studied the item and obtained a blueprint!
cf-blueprint-table-popup-fail-study = Failed to study the item.
cf-blueprint-table-popup-invalid-study-config = This item cannot be studied into a blueprint.
cf-blueprint-table-popup-no-item = You are not holding an item.
cf-blueprint-table-popup-slot-occupied = The main slot is already occupied.
cf-blueprint-table-popup-inserted-storage = Item inserted into storage.
cf-blueprint-table-popup-inserted-slot = Item inserted into main slot.
cf-blueprint-table-popup-removed = Item removed.
cf-blueprint-table-popup-invalid-slot-item = This item cannot be placed in the main slot.

# Blueprint Table UI
cf-blueprint-table-slot-title = Main Slot
cf-blueprint-table-info-title = Information
cf-blueprint-table-ops-title = Operations
cf-blueprint-table-execute = Execute
cf-blueprint-table-op-restore = Restore
cf-blueprint-table-op-copy = Copy
cf-blueprint-table-op-study = Study
cf-blueprint-table-op-repair = Repair
cf-blueprint-table-condition-item = [color=green]Item:[/color] {$name}
cf-blueprint-table-condition-blueprint = [color=yellow]Recipe:[/color] {$recipe}
cf-blueprint-table-condition-generation = [color=lightblue]Generation:[/color] Gen {$gen}
cf-blueprint-table-condition-uses = [color=yellow]Uses:[/color] {$remaining}/{$max}
cf-blueprint-table-condition-faded = [color=orange]Status: Faded[/color]
cf-blueprint-table-condition-study-chance = [color=lightblue]Study Chance:[/color] {$chance}%
cf-blueprint-table-condition-empty = Insert a blueprint or an item to study.

# Recycler Workbench
cf-recycler-workbench-title = Recycler Workbench
cf-recycler-input-header = Input
cf-recycler-estimated-header = Estimated Output
cf-recycler-output-header = Output
cf-recycler-extract-all = Extract All
cf-recycler-disassemble = Recycle All
cf-recycler-empty-input = No items to recycle
cf-recycler-no-estimates = Add items to see estimates
cf-recycler-empty-output = No recycled materials
cf-recycler-busy = Recycling in progress...
cf-recycler-not-recyclable = This item cannot be recycled.
cf-recycler-not-allowed = This item is not allowed in the recycler.

# Smelting Furnace
cf-furnace-title = Smelting Furnace
cf-furnace-too-cold = The furnace is too cold to cast this recipe.
cf-furnace-reagent-solidified = The {$reagent} has solidified and cannot be cast.
cf-furnace-item-not-allowed = This item cannot be inserted here.
cf-furnace-not-smeltable = This item cannot be smelted.
cf-furnace-not-fuel = This item cannot be used as fuel.
cf-furnace-crucible-full = The crucible is full! Some items were not smelted.

# Smelting Furnace UI
cf-furnace-input-header = Input
cf-furnace-status-header = Status
cf-furnace-fuel-header = Fuel
cf-furnace-crucible-header = Crucible
cf-furnace-recipes-header = Recipes
cf-furnace-details-header = Recipe Details
cf-furnace-temperature = Temperature:
cf-furnace-ignite = Ignite
cf-furnace-extinguish = Extinguish
cf-furnace-cast = Cast
cf-furnace-cannot-remove-input = Input items cannot be removed - they will be smelted automatically.
cf-furnace-fuel-empty = No fuel
cf-furnace-no-fuel-items = Add fuel items
cf-furnace-empty-input = No items to smelt
cf-furnace-empty-crucible = Crucible is empty
cf-furnace-no-recipes = No recipes available
cf-furnace-select-recipe = Select a recipe to view details
cf-furnace-recipe-unavailable = Recipe no longer available
cf-furnace-result = Result: {$result}
cf-furnace-ready-to-cast = Ready to cast!
cf-furnace-cannot-cast = Cannot cast
cf-furnace-solid-suffix = (Solid)
cf-furnace-needs-heat = (Need +{$temp}K)

# Smelting Categories
cf-cat-smelting-ingots = Ingots
cf-cat-smelting-alloys = Alloys
cf-cat-smelting-parts = Parts
cf-cat-smelting-test = Test

# Smelting Recipes - Ingots
cf-recipe-gold-ingot = Gold Ingot
cf-recipe-gold-ingot-desc = Cast a gold ingot from molten aurum.
cf-recipe-gold-nugget = Gold Nugget
cf-recipe-gold-nugget-desc = Cast a small gold nugget.

# Smelting Recipes - Test
cf-recipe-test-iron-bar = Iron Bar (Test)
cf-recipe-test-iron-bar-desc = Test recipe: cast an iron bar.
cf-recipe-test-copper-bar = Copper Bar (Test)
cf-recipe-test-copper-bar-desc = Test recipe: cast a copper bar.
cf-recipe-test-aluminum-bar = Aluminum Bar (Test)
cf-recipe-test-aluminum-bar-desc = Test recipe: cast an aluminum bar.
cf-recipe-test-bronze = Bronze Alloy (Test)
cf-recipe-test-bronze-desc = Test recipe: cast a bronze alloy from copper and iron.
cf-recipe-test-coin = Gold Coin (Test)
cf-recipe-test-coin-desc = Test recipe: cast a small gold coin.

# Stacks
stack-fallout-aurum = aurum
stack-cf-shavings-gold = gold shavings
stack-cf-shavings-iron = iron shavings
stack-cf-shavings-copper = copper shavings
stack-cf-shavings-aluminum = aluminum shavings
stack-cf-shavings-mixed = mixed shavings
stack-cf-fuel-wood = firewood
stack-cf-fuel-coal = coal
