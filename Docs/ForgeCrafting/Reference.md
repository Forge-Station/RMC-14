# Reference

This section provides technical details on the components, requirements, and conditions used in the Forge Crafting System.

## Components

### `CFWorkbenchComponent`
The primary component for any crafting station.

| Field | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `StorageContainerId` | `string` | `"cf_workbench_storage"` | Container ID for ingredients. |
| `RecipesContainerId` | `string` | `"cf_workbench_recipes"` | Container ID for blueprints (Recipe Book). |
| `CraftSpeed` | `float` | `1.0` | Multiplier for crafting speed. Higher is faster. |
| `CraftSound` | `SoundSpecifier` | `null` | Sound played during crafting (looping). |
| `StorageWhitelist` | `EntityWhitelist` | `null` | If set, restricts what can be inserted into storage. |
| `RecipeWhitelist` | `EntityWhitelist` | `null` | If set, restricts what can be inserted into the recipe book. |
| `BuiltinBlueprints` | `List<EntProtoId>` | `[]` | List of blueprint entities spawned and locked into the workbench on map init. |

---

## Requirements (`CFCraftRequirement`)

Requirements determine what is needed to **start** a craft and what is **consumed** upon completion.

| Type | Description | YAML Example |
| :--- | :--- | :--- |
| `CFStackResource` | Consumes a specific amount of a stackable item (e.g., Materials). | <pre>stack: Steel<br>count: 5</pre> |
| `CFProtoIdResource` | Consumes specific entities by Prototype ID. Can verify parent hierarchy. | <pre>protoId: Cable<br>count: 2<br>allowDerived: true</pre> |
| `CFSolutionResource` | Consumes liquid reagents from any container in the workbench. | <pre>reagent: Water<br>amount: 10<br>purity: 0.5</pre> |
| `CFToolRequirement` | Checks for the presence of a tool. **Not Consumed.** | <pre>toolProtoId: Welder<br>allowDerived: true</pre> |
| `CFTagRequirement` | Checks for an entity with a specific Tag. **Not Consumed.** Requires an icon prototype for UI. | <pre>tag: Pen<br>iconPrototype: Pen</pre> |

### Full Example
```yaml
- type: CFStackResource
  stack: Steel
  count: 5
- type: CFToolRequirement
  toolProtoId: Welder
```

---

## Conditions (`CFCraftCondition`)

Conditions are checks that run before or after crafting but do not consume items. They are often used for safety checks or side effects.

| Type | Description | YAML Example |
| :--- | :--- | :--- |
| `CFWelderEyeProtectionCondition` | Checks if the user is wearing eye protection. If failed, applies temporary blindness. | <pre>statusEffectTime: 10 # Seconds<br>statusEffectProto: CFStatusEffectTemporaryBlindness</pre> |

---

## Access Restrictions

These fields on `CFCraftingPrototype` control who can see and use a recipe.

| Field | Type | Description |
| :--- | :--- | :--- |
| `AvailableJobs` | `List<ProtoId<JobPrototype>>` | Only players with this Job can craft. |
| `AvailableFaction` | `List<ProtoId<DepartmentPrototype>>` | Only players in this Department can craft. |
| `RequiredWorkbench` | `EntProtoId?` | Recipe only works on this specific workbench prototype. |
| `WorkbenchWhitelist` | `EntityWhitelist?` | Recipe works on any workbench matching this whitelist. |
