# CF Crafting (Forge) — список ID и полный сценарий тестирования

Документ покрывает обе подсистемы:
- **Крафт на верстаке**: прототипы `CFCraftingRecipe`, разблокировка через предметы-чертежи с `CFBlueprintComponent`.
- **Light crafting**: прототипы `CFLightCraftingRecipe`, крафт через `InteractUsing` (использование предмета на другом предмете).

Также покрыты все реализованные типы требований/условий:
- Requirements: `CFStackResource`, `CFMaterialResource`, `CFProtoIdResource`, `CFSolutionResource`, `CFToolRequirement`
- Conditions: `CFWelderEyeProtectionCondition`
- Reverse crafting: **Disassemble** (в UI верстака)

---

## 0) Предпосылки

1. **Тестируй не ghost-ом**. Часть рецептов требует `Mind`/`Job`, а также проверяется состояние моба (нельзя крафтить в incapacitated).
2. Для действий вида **«заспавнить id …»** используй админ-меню спавна сущностей по **Prototype ID** (или вашу консольную команду спавна, если она включена в сборке).
3. Для вставки предметов в верстак:
   - держи предмет в активной руке и **используй на верстаке** (InteractUsing) — система сама выберет контейнер: чертежи → `Recipes`, остальное → `Storage`;
   - либо открой UI верстака и используй кнопки **Insert/Remove**.

---

## 1) Список существующих ID (Forge CF Crafting)

Ниже перечислены **все ID**, которые относятся к CF Crafting и лежат в `Resources/Prototypes/_Forge/**` (плюс тестовый пакет в `_Forge/Test`).

### 1.1 Верстаки (entity prototypes, можно спавнить)

Из `Resources/Prototypes/_Forge/Entities/Structures/cf_workbenches.yml`:
- `CFWorkbenchGeneral`
- `CFWorkbenchWeapon`

Тестовые (из `Resources/Prototypes/_Forge/Test/cf_test_crafting.yml`):
 - `CFTestWorkbench`
 - `CFTestWorkbenchWeaponOnly`
 - `CFTestWorkbenchWhitelistBench`
 - `CFTestWorkbenchAmmo`
 - `CFTestWorkbenchArmor`
 - `CFTestWorkbenchFirearms`
 - `CFTestWorkbenchMelee`
 - `CFTestWorkbenchWorkshop`
- `CFTestWorkbenchChemistry`

Базовый абстрактный (обычно не спавнится):
- `CFWorkbenchBase`

### 1.2 Чертежи/Blueprints (entity prototypes, можно спавнить)

Демо-набор (из `Resources/Prototypes/_Forge/Entities/Items/cf_blueprints.yml`):
- `CFBlueprintTestItem` → рецепт `CFRecipeTestItem`
- `CFBlueprintWeaponExample` → рецепт `CFRecipeWeaponExample`
- `CFBlueprintParentKnifeDemo` → рецепт `CFRecipeParentKnifeDemo`
- `CFBlueprintExactKnifeDemo` → рецепт `CFRecipeExactKnifeDemo`
- `CFBlueprintMultiKnifeDemo` → рецепт `CFRecipeMultiKnifeDemo`
- `CFBlueprintMultiParentKnifeDemo` → рецепт `CFRecipeMultiParentKnifeDemo`
- `CFBlueprintMultiParentRifleDemo` → рецепт `CFRecipeMultiParentRifleDemo`
- `CFBlueprintSolutionAnyEthanol` → рецепт `CFRecipeSolutionAnyEthanol`
- `CFBlueprintSolutionEthanol50` → рецепт `CFRecipeSolutionEthanol50`
- `CFBlueprintSolutionEthanol80` → рецепт `CFRecipeSolutionEthanol80`

Тестовый пакет (из `Resources/Prototypes/_Forge/Test/cf_test_crafting.yml`):
 - `CFTestBlueprintStackSteel` → `CFTestRecipeStackSteel`
 - `CFTestBlueprintMaterialSteel` → `CFTestRecipeMaterialSteel`
 - `CFTestBlueprintMultiStack` → `CFTestRecipeMultiStack`
 - `CFTestBlueprintWhitelistKey` → `CFTestRecipeWhitelistUnlockedA` (через `recipeWhitelist`)
 - `CFTestBlueprintWhitelistKeyB` → `CFTestRecipeWhitelistUnlockedB` (через `recipeWhitelist`)
 - `CFTestBlueprintWorkbenchWhitelist` → `CFTestRecipeWorkbenchWhitelist` (через `workbenchWhitelist`)
 - `CFTestBlueprintToolWelder` → `CFTestRecipeToolWelder`
 - `CFTestBlueprintMultiTool` → `CFTestRecipeMultiTool`
 - `CFTestBlueprintToolPlusResources` → `CFTestRecipeToolPlusResources`
 - `CFTestBlueprintEyeProtection` → `CFTestRecipeEyeProtection`
 - `CFTestBlueprintProtoIdExact` → `CFTestRecipeProtoIdExact`
- `CFTestBlueprintProtoIdDerived` → `CFTestRecipeProtoIdDerived`
- `CFTestBlueprintMultiProtoId` → `CFTestRecipeMultiProtoId`
- `CFTestBlueprintSolutionAny` → `CFTestRecipeSolutionAny`
- `CFTestBlueprintSolution50` → `CFTestRecipeSolution50`
- `CFTestBlueprintSolution80` → `CFTestRecipeSolution80`
- `CFTestBlueprintMultipleOutput` → `CFTestRecipeMultipleOutput`
- `CFTestBlueprintDisassemble` → `CFTestRecipeDisassemble`
- `CFTestBlueprintJobEngineer` → `CFTestRecipeJobEngineer`
- `CFTestBlueprintJobMedical` → `CFTestRecipeJobMedical`
- `CFTestBlueprintFactionEngineering` → `CFTestRecipeFactionEngineering`
- `CFTestBlueprintMultiFaction` → `CFTestRecipeMultiFaction`
- `CFTestBlueprintJobPlusFaction` → `CFTestRecipeJobPlusFaction`
- `CFTestBlueprintWorkbenchSpecific` → `CFTestRecipeWorkbenchSpecific`
- `CFTestBlueprintComplex` → `CFTestRecipeComplex`

- `CFTestBlueprintUsesOne` → `CFTestRecipeBlueprintUsesOne`
- `CFTestBlueprintUsesPartial` → `CFTestRecipeBlueprintUsesPartial`
- `CFTestBlueprintUsesZero` → `CFTestRecipeBlueprintUsesZero`

- `CFTestBlueprintAmmoPistolBox` → `CFTestRecipeAmmoPistolBox`
- `CFTestBlueprintAmmoRifleBox` → `CFTestRecipeAmmoRifleBox`
- `CFTestBlueprintAmmoShotgunBox` → `CFTestRecipeAmmoShotgunBox`
- `CFTestBlueprintArmorBasic` → `CFTestRecipeArmorBasic`
- `CFTestBlueprintArmorBasicSlim` → `CFTestRecipeArmorBasicSlim`
- `CFTestBlueprintArmorBulletproof` → `CFTestRecipeArmorBulletproof`
- `CFTestBlueprintGunPistolMk58` → `CFTestRecipeGunPistolMk58`
- `CFTestBlueprintGunRifleAk` → `CFTestRecipeGunRifleAk`
- `CFTestBlueprintGunShotgunKammerer` → `CFTestRecipeGunShotgunKammerer`
- `CFTestBlueprintMeleeCombatKnife` → `CFTestRecipeMeleeCombatKnife`
- `CFTestBlueprintMeleeKukriKnife` → `CFTestRecipeMeleeKukriKnife`
- `CFTestBlueprintMeleeSurvivalKnife` → `CFTestRecipeMeleeSurvivalKnife`
- `CFTestBlueprintClothingBootsWork` → `CFTestRecipeClothingBootsWork`
- `CFTestBlueprintClothingBootsWinter` → `CFTestRecipeClothingBootsWinter`
- `CFTestBlueprintClothingGlovesLeather` → `CFTestRecipeClothingGlovesLeather`
- `CFTestBlueprintChemPillBicaridine` → `CFTestRecipeChemPillBicaridine`
- `CFTestBlueprintChemPillDermaline` → `CFTestRecipeChemPillDermaline`
- `CFTestBlueprintChemPillHyronalin` → `CFTestRecipeChemPillHyronalin`

- `CFTestBlueprintTagPen` → `CFTestRecipeTagPen` (CFTagRequirement с тегом Pen)
- `CFTestBlueprintTagWrite` → `CFTestRecipeTagWrite` (CFTagRequirement с тегом Write)
- `CFTestBlueprintMultiTag` → `CFTestRecipeMultiTag` (несколько CFTagRequirement)
- `CFTestBlueprintTagPlusTool` → `CFTestRecipeTagPlusTool` (комбинация CFTagRequirement + CFToolRequirement)

Базовый абстрактный (обычно не спавнится):
- `CFBlueprintBase`

### 1.3 Рецепты верстака (prototype IDs, **не** entity, напрямую не спавнятся)

Из `Resources/Prototypes/_Forge/Recipes/cf_crafting_recipes.yml`:
- `CFRecipeTestItem`
- `CFRecipeWeaponExample`
- `CFRecipeParentKnifeDemo`
- `CFRecipeExactKnifeDemo`
- `CFRecipeMultiKnifeDemo`
- `CFRecipeMultiParentKnifeDemo`
- `CFRecipeMultiParentRifleDemo`
- `CFRecipeSolutionAnyEthanol`
- `CFRecipeSolutionEthanol50`
- `CFRecipeSolutionEthanol80`

Тестовый пакет (из `Resources/Prototypes/_Forge/Test/cf_test_crafting.yml`):
 - `CFTestRecipeStackSteel`
 - `CFTestRecipeMultiStack`
 - `CFTestRecipeWhitelistUnlockedA`
 - `CFTestRecipeWhitelistUnlockedB`
 - `CFTestRecipeWorkbenchWhitelist`
 - `CFTestRecipeMaterialSteel`
 - `CFTestRecipeToolWelder`
 - `CFTestRecipeMultiTool`
 - `CFTestRecipeToolPlusResources`
 - `CFTestRecipeEyeProtection`
- `CFTestRecipeProtoIdExact`
- `CFTestRecipeProtoIdDerived`
- `CFTestRecipeMultiProtoId`
- `CFTestRecipeSolutionAny`
- `CFTestRecipeSolution50`
- `CFTestRecipeSolution80`
- `CFTestRecipeMultipleOutput`
- `CFTestRecipeDisassemble`
- `CFTestRecipeJobEngineer`
- `CFTestRecipeJobMedical`
- `CFTestRecipeFactionEngineering`
- `CFTestRecipeMultiFaction`
- `CFTestRecipeJobPlusFaction`
- `CFTestRecipeWorkbenchSpecific`
- `CFTestRecipeComplex`

- `CFTestRecipeBlueprintUsesOne`
- `CFTestRecipeBlueprintUsesPartial`
- `CFTestRecipeBlueprintUsesZero`

- `CFTestRecipeAmmoPistolBox`
- `CFTestRecipeAmmoRifleBox`
- `CFTestRecipeAmmoShotgunBox`
- `CFTestRecipeArmorBasic`
- `CFTestRecipeArmorBasicSlim`
- `CFTestRecipeArmorBulletproof`
- `CFTestRecipeGunPistolMk58`
- `CFTestRecipeGunRifleAk`
- `CFTestRecipeGunShotgunKammerer`
- `CFTestRecipeMeleeCombatKnife`
- `CFTestRecipeMeleeKukriKnife`
- `CFTestRecipeMeleeSurvivalKnife`
- `CFTestRecipeClothingBootsWork`
- `CFTestRecipeClothingBootsWinter`
- `CFTestRecipeClothingGlovesLeather`
- `CFTestRecipeChemPillBicaridine`
- `CFTestRecipeChemPillDermaline`
- `CFTestRecipeChemPillHyronalin`

- `CFTestRecipeTagPen` (CFTagRequirement с тегом Pen)
- `CFTestRecipeTagWrite` (CFTagRequirement с тегом Write)
- `CFTestRecipeMultiTag` (несколько CFTagRequirement)
- `CFTestRecipeTagPlusTool` (комбинация CFTagRequirement + CFToolRequirement)

### 1.4 Категории (prototype IDs, не entity)

Из `Resources/Prototypes/_Forge/Recipes/cf_crafting_categories.yml`:
- `CFCatWeapons`
- `CFCatArmor`
- `CFCatTools`
- `CFCatMedical`
- `CFCatConstruction`
- `CFCatMisc`

Тестовый пакет (из `Resources/Prototypes/_Forge/Test/cf_test_crafting.yml`):
- `CFCatTestBasic`
- `CFCatTestTools`
- `CFCatTestConditions`
- `CFCatTestMaterials`
- `CFCatTestSolutions`

### 1.5 Light crafting рецепты (prototype IDs, не entity)

Из `Resources/Prototypes/_Forge/Recipes/cf_light_recipes.yml`:
- `CFLightRecipeExample`
- `CFLightRecipeWithKit`
- `CFLightRecipeKitRodMulti`
- `CFLightRecipeKitWood`

Тестовый пакет (из `Resources/Prototypes/_Forge/Test/cf_test_crafting.yml`):
- `CFTestLightRecipeSimple`
- `CFTestLightRecipeKeepFirst`
- `CFTestLightRecipeKeepSecond`
- `CFTestLightRecipeStackConsume`
- `CFTestLightRecipeDerived`
- `CFTestLightRecipeExact`
- `CFTestLightRecipeMultiResult`
- `CFTestLightRecipeTagMatch`
- `CFTestLightRecipeTagPlusProto`
- `CFTestLightRecipeLongTime`
- `CFTestLightRecipeSwappable`

### 1.6 Light crafting ингредиенты/киты (entity prototypes)

Skins kit (из `Resources/Prototypes/_Forge/Entities/Items/cf_skins_kits.yml`):
- `CFSkinsKitTest`

Тестовые ингредиенты (из `Resources/Prototypes/_Forge/Entities/Items/cf_light_craft_test.yml`):
- `CFCraftRodMetal`
- `CFCraftWoodPlank`

Тестовый пакет (из `Resources/Prototypes/_Forge/Test/cf_test_crafting.yml`):
- `CFTestLightRod`
- `CFTestLightSteel`
- `CFTestLightGlass`
- `CFTestLightSteelStack`
- `CFTestLightGlassStack`
- `CFTestLightWrench`
- `CFTestLightScrewdriver`
- `CFTestLightItemA`
- `CFTestLightItemAChild`
- `CFTestLightItemB`
- `CFTestLightTaggedMetal`
- `CFTestLightTaggedSheet`

Базовый абстрактный (обычно не спавнится):
- `CFSkinsKitBase`

### 1.7 Сущности для ProtoId/Derived демо (entity prototypes)

Из `Resources/Prototypes/_Forge/Entities/Items/cf_parent_demo.yml`:
- `CFCraftKnifeBaseDemo`
- `CFCraftKnifeVariantDemo`
- `CFCraftKnifeProductDemo`
- `CFCraftExactBaseDemo`
- `CFCraftExactVariantDemo`
- `CFCraftExactProductDemo`
- `CFCraftMultiBaseDemo`
- `CFCraftMultiChildDemo`
- `CFCraftMultiGrandchildDemo`
- `CFCraftMultiProductDemo`
- `CFCraftMultiParentBaseDemo`
- `CFCraftAltBaseDemo`
- `CFCraftMultiParentChildDemo`
- `CFCraftMultiParentProductDemo`
- `CFCraftMultiParentRifleDemo`
- `CFCraftMultiParentRifleProductDemo`

Из `Resources/Prototypes/_Forge/Entities/Items/cf_crafting_test_items.yml`:
- `WeaponPartExample`
- `WeaponExample`

Тестовый пакет (из `Resources/Prototypes/_Forge/Test/cf_test_crafting.yml`):
- `CFTestComponentBase`
- `CFTestComponentChild`
- `CFTestComponentGrandchild`
- `CFTestComponentExact`

### 1.8 Сущности для Solution/Purity тестов (entity prototypes)

Из `Resources/Prototypes/_Forge/Entities/Items/cf_solution_tests.yml`:
- `CFSolutionTestBottlePure`
- `CFSolutionTestBottleDiluted`
- `CFSolutionTestBottleMixed`
- `CFCraftSolutionResultAny`
- `CFCraftSolutionResultMedium`
- `CFCraftSolutionResultHigh`

Тестовый пакет (из `Resources/Prototypes/_Forge/Test/cf_test_crafting.yml`):
- `CFTestSolutionPureWater`
- `CFTestSolutionMixed50`
- `CFTestSolutionHighPurity`
- `CFTestSolutionPureEthanol`
- `CFTestSolutionLowPurity`

### 1.9 Результаты тестового верстака (entity prototypes)

Тестовый пакет (из `Resources/Prototypes/_Forge/Test/cf_test_crafting.yml`):
- `CFTestResultBasic`
- `CFTestResultStack`
- `CFTestResultMaterial`
- `CFTestResultTool`
- `CFTestResultMultiTool`
- `CFTestResultEyeProtection`
- `CFTestResultSolution`
- `CFTestResultMultiple`
- `CFTestResultDerived`
- `CFTestResultDisassemble`

### 1.10 Прочее

Тестовый спавнер (из `Resources/Prototypes/_Forge/Test/cf_test_crafting.yml`):
- `CFTestCraftingSpawner`

Status effect для условия “без защиты глаз” (из `Resources/Prototypes/_Forge/Entities/StatusEffects/status_effects.yml`):
- `CFStatusEffectTemporaryBlindness`

Tag-прототипы (из `Resources/Prototypes/_Forge/Tags/cf_tags.yml` и `Resources/Prototypes/_Forge/tags.yml`):
 - `CFWorkbench`
 - `CFBlueprint`
 - `CFCraftable`
 - `CFTestTag`
 - `CFTestWorkbenchWhitelist`
 - `CFTestBlueprintWhitelistKey`

---

## 2) Общий шаблон теста верстачного рецепта (CFCraftingRecipe)

Используй этот шаблон для каждого рецепта ниже (в пунктах “Входные данные” будет указано, что именно спавнить и куда класть).

1. **Заспавнить верстак** (из списка “Верстаки”) рядом с собой.
2. **Открыть UI верстака** (использовать/кликнуть по верстаку).
3. **Заспавнить нужный чертёж** (Blueprint entity).
4. **Взять чертёж** в активную руку.
5. **Вставить чертёж** в контейнер рецептов:
   - либо использовать чертёж на верстаке (InteractUsing),
   - либо в UI нажать `Insert` в секцию `Recipes`.
6. **Заспавнить ингредиенты/ресурсы/инструменты** для требований рецепта.
7. **Вставить ингредиенты** в `Storage` контейнер верстака (InteractUsing или кнопка `Insert` → `Storage`).
8. В UI **выбрать рецепт** по ID/названию и **проверить**, что:
   - рецепт виден (чертёж вставлен, ограничения по верстаку/должности соблюдены),
   - требования показывают корректные счётчики (например `3/5`),
   - кнопка `Craft` становится активной только когда всего достаточно.
9. Нажать `Craft`, **дождаться DoAfter**, проверить:
   - результат(ы) появились (обычно внутри `Storage`),
   - расходники потребились, инструменты (tool requirements) остались,
   - если есть `conditions`, крафт не заблокирован, но эффекты применились при провале условия.
10. (Опционально) **Отменить DoAfter**: во время крафта сделать шаг/получить урон → крафт должен отмениться, ресурсы не списаться.

---

## 3) Верстак: тестовый пакет (cf_test_crafting.yml)

Рекомендуемый быстрый старт:
1. Заспавнить `CFTestCraftingSpawner` — он выдаст почти всё (верстаки, чертежи, материалы, инструменты, растворы).
2. Дальше выполнять тест-кейсы ниже.

### 3.1 `CFTestRecipeStackSteel` (CFStackResource, базовый расход стека)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintStackSteel`
- Ресурс: любой стек с `stackType: Steel` (в спавнере есть `SheetSteel10`)

Проверки:
1. Выполнить общий шаблон (раздел 2).
2. Убедиться, что со стека списалось ровно `5` единиц стали.

### 3.2 `CFTestRecipeMultiStack` (несколько CFStackResource)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintMultiStack`
- Ресурсы: сталь `Steel` (например `SheetSteel10`) + стекло `Glass` (например `SheetGlass10`)

Проверки:
1. Выполнить общий шаблон.
2. Убедиться, что крафт не доступен, пока не хватает хотя бы одного ресурса.
3. Убедиться, что списание происходит по обоим стекам.

### 3.3 `CFTestRecipeMaterialSteel` (CFMaterialResource, PhysicalComposition)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintMaterialSteel`
- Ресурс: любой предмет(ы) с `PhysicalComposition` содержащим `Steel` (в комментариях теста: `SheetSteel` ≈ 100 Steel за единицу)

Проверки:
1. Выполнить общий шаблон.
2. Проверить, что счётчик доступного материала считает **суммарно** по всем предметам.
3. Проверить частичное потребление: если требуется не кратно стеку — система должна уменьшить стек на нужное число единиц.

### 3.4 `CFTestRecipeToolWelder` (CFToolRequirement, инструмент не расходуется)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintToolWelder`
- Инструмент: `Welder` (или наследник)

Проверки:
1. Выполнить общий шаблон.
2. Убедиться, что `Welder` **остаётся** в `Storage` после крафта.

### 3.5 `CFTestRecipeMultiTool` (несколько CFToolRequirement)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintMultiTool`
- Инструменты: `Welder`, `Screwdriver`, `Crowbar`

Проверки:
1. Выполнить общий шаблон.
2. Убедиться, что рецепт недоступен, пока отсутствует любой из инструментов.
3. Убедиться, что инструменты не расходуются.

### 3.6 `CFTestRecipeToolPlusResources` (tool + CFStackResource)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintToolPlusResources`
- Инструмент: `Welder`
- Ресурс: `Steel` (например `SheetSteel10`)

Проверки:
1. Выполнить общий шаблон.
2. Проверить: сталь расходуется, сварка остаётся.

### 3.7 `CFTestRecipeEyeProtection` (CFWelderEyeProtectionCondition)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintEyeProtection`
- В `Storage`: `Welder` + `Steel` (для рецепта нужно 2)
- Для игрока: без защиты глаз / с защитой глаз (в спавнере есть `ClothingHeadHatWelding`)

Проверки:
1. Выполнить общий шаблон **без** `ClothingHeadHatWelding`.
2. Убедиться: крафт проходит, но появляется попап и накладывается временная слепота (`CFStatusEffectTemporaryBlindness`).
3. Повторить крафт **в защите глаз** → крафт без побочного эффекта.

### 3.8 `CFTestRecipeProtoIdExact` (CFProtoIdResource exact-only)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintProtoIdExact`
- Ингредиенты (из тестового пакета): `CFTestComponentExact` (подходит), а также для отрицательных тестов: `CFTestComponentBase`, `CFTestComponentChild`, `CFTestComponentGrandchild`

Проверки:
1. Вставить в `Storage` только `CFTestComponentBase` → рецепт должен быть некрафтабельным.
2. Вставить `CFTestComponentExact` → рецепт должен стать крафтабельным.
3. После крафта `CFTestComponentExact` должен быть удалён/потреблён.

### 3.9 `CFTestRecipeProtoIdDerived` (CFProtoIdResource allowDerived=true)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintProtoIdDerived`
- Ингредиенты: любой из `CFTestComponentBase` / `CFTestComponentChild` / `CFTestComponentGrandchild`

Проверки:
1. Проверить, что подойдут и базовый, и наследники.
2. После крафта выбранный ингредиент должен быть удалён/потреблён.

### 3.10 `CFTestRecipeMultiProtoId` (смешанный exact + derived)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintMultiProtoId`
- Ингредиенты: `CFTestComponentExact` + (любой из `CFTestComponentBase` / `CFTestComponentChild` / `CFTestComponentGrandchild`)

Проверки:
1. Рецепт крафтабелен только при наличии **обоих** требований.
2. После крафта должны быть удалены оба требуемых предмета.

### 3.11 `CFTestRecipeSolutionAny` (CFSolutionResource, без purity)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintSolutionAny`
- Раствор: любой контейнер из набора `CFTestSolution*`, где есть достаточно `Water` (например `CFTestSolutionPureWater`)

Проверки:
1. Выполнить общий шаблон.
2. Убедиться, что из раствора удалилось `20u` воды (контейнер остаётся, меняется состав).

### 3.12 `CFTestRecipeSolution50` (CFSolutionResource purity=0.5)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintSolution50`
- Контейнеры: `CFTestSolutionMixed50` (должен подойти), `CFTestSolutionLowPurity` (не должен), `CFTestSolutionHighPurity` (должен)

Проверки:
1. Вставить только `CFTestSolutionLowPurity` → рецепт некрафтабелен.
2. Заменить на `CFTestSolutionMixed50` → рецепт крафтабелен.
3. После крафта из подходящих растворов списывается `15u` этанола.

### 3.13 `CFTestRecipeSolution80` (CFSolutionResource purity=0.8)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintSolution80`
- Контейнеры: `CFTestSolutionHighPurity` / `CFTestSolutionPureEthanol` (подходят), `CFTestSolutionMixed50` (не подходит)

Проверки:
1. Проверить, что `CFTestSolutionMixed50` не засчитывается.
2. Проверить списание `20u` этанола из подходящего раствора.

### 3.14 `CFTestRecipeMultipleOutput` (resultCount > 1)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintMultipleOutput`
- Ресурс: `Steel` (например `SheetSteel10`)

Проверки:
1. Выполнить общий шаблон.
2. Убедиться, что за один крафт появилось `3` результата (`CFTestResultMultiple` ×3).

### 3.15 `CFTestRecipeDisassemble` (Disassemble: возврат CFStackResource)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintDisassemble`
- Ресурсы: `Steel` (5) + `Glass` (3)

Проверки:
1. Скрафтить результат `CFTestResultDisassemble`.
2. Не вынимая из `Storage`, в UI выбрать рецепт `CFTestRecipeDisassemble` и нажать `Disassemble` на этом результате.
3. Убедиться, что результат удалён, а в `Storage` вернулась часть стеков (для каждого юнита шанс `0.7`).

### 3.16 `CFTestRecipeJobEngineer` (availableJobs)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintJobEngineer`
- Ресурс: `Steel` (2)
- Требуемые job id: `CMChiefEngineer`, `CMOrdnanceTech`

Проверки:
1. Войти/переспавниться как `CMChiefEngineer` → рецепт должен быть виден и работать.
2. Войти как любая другая работа (например `CMDoctor`) → рецепт не должен быть виден/доступен.

### 3.17 `CFTestRecipeJobMedical` (availableJobs)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintJobMedical`
- Ресурс: `Glass` (2)
- Требуемые job id: `CMDoctor`, `CMResearcher`

Проверки аналогичны 3.16.

### 3.18 `CFTestRecipeFactionEngineering` (availableFaction/department)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintFactionEngineering`
- Ресурс: `Steel` (3)
- Инструмент: `Wrench`
- Требуемый департамент: `CMEngineering`

Проверки:
1. Войти как любая работа из `CMEngineering` → рецепт доступен.
2. Войти как работа из другого департамента → рецепт недоступен.

### 3.19 `CFTestRecipeMultiFaction` (несколько доступных департаментов)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintMultiFaction`
- Ресурс: `Steel` (1)
- Допустимые департаменты: `CMEngineering` или `Command`

Проверки:
1. Проверить доступность как Engineering.
2. Проверить доступность как Command.
3. Проверить недоступность как любой иной департамент.

### 3.20 `CFTestRecipeJobPlusFaction` (job + department одновременно)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintJobPlusFaction`
- Ресурс: `Steel` (1)
- Требования: `availableJobs: [CMChiefEngineer]` и `availableFaction: [CMEngineering]`

Проверки:
1. Войти как `CMChiefEngineer` (и убедиться, что его департамент = `CMEngineering`) → рецепт доступен.
2. Войти как другая работа из `CMEngineering` → рецепт недоступен (job не совпал).
3. Войти как `CMChiefEngineer`, но с другим департаментом (если есть такая настройка/сервер позволяет) → рецепт недоступен (faction не совпал).

### 3.21 `CFTestRecipeWorkbenchSpecific` (requiredWorkbench)

Входные данные:
- Верстаки: `CFTestWorkbench` и `CFTestWorkbenchWeaponOnly`
- Чертёж: `CFTestBlueprintWorkbenchSpecific`
- Ресурс: `Steel` (2)

Проверки:
1. Вставить чертёж в `CFTestWorkbenchWeaponOnly` → рецепт виден и крафтится.
2. Вставить тот же чертёж в обычный `CFTestWorkbench` → рецепт не должен появиться.

### 3.22 `CFTestRecipeComplex` (всё сразу)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintComplex`
- Ресурсы: `Steel` (10), `Glass` (5)
- Инструменты: `Welder`, `Screwdriver`
- Раствор: любой контейнер с `Water` ≥ `10u` (например `CFTestSolutionPureWater`)
- (Опционально) защита глаз: `ClothingHeadHatWelding`

Проверки:
1. Выполнить общий шаблон.
2. Убедиться, что рецепт становится крафтабельным только когда выполнены **все** типы требований.
3. Проверить `condition`: без защиты глаз крафт проходит, но даёт побочный эффект; с защитой - нет.
4. (Опционально) протестировать отмену DoAfter (движение/урон).

### 3.23 Blueprints: uses/maxUses (дефолт 12 на всех чертежах)

Входные данные:
- Любой верстак: `CFTestWorkbench`
- Любой чертёж из тестов/демо, где в прототипе не указаны `maxUses/usesRemaining` (например `CFTestBlueprintStackSteel`)

Проверки:
1. Взять чертёж в руку и сделать `Examine` → должно быть `Uses: 12/12` и **без** статуса `Выцветший`.
2. Вставить чертёж в `Recipe book` и открыть UI → в списке книги рецептов рядом с названием должен показываться счётчик `(12/12)`.

### 3.24 `CFTestRecipeBlueprintUsesOne` (чертёж одноразовый, maxUses=1)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintUsesOne`
- Ресурс: любой стек с `stackType: Steel` (например `SheetSteel10`)

Проверки:
1. `Examine` чертежа в руке → `Uses: 1/1`.
2. Вставить чертёж в верстак → в книге рецептов показывается `(1/1)`.
3. Выполнить крафт 1 раз → uses становится `0/1`, появляется статус `Выцветший`.
4. Рецепт остаётся видимым, но становится **недоступным** (кнопка `Craft` отключена) даже при наличии ресурсов.
5. Достать чертёж из книги и сделать `Examine` → показывает `Uses: 0/1` и `Выцветший`.

### 3.25 `CFTestRecipeBlueprintUsesPartial` (чертёж частично использован, 6/12)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintUsesPartial`
- Ресурс: любой стек с `stackType: Steel` (например `SheetSteel10`)

Проверки:
1. `Examine` чертежа в руке → `Uses: 6/12`.
2. Вставить чертёж и выполнить крафт 1 раз → `Uses: 5/12`.
3. Выполнить крафт ещё 5 раз → `Uses: 0/12` + статус `Выцветший`, крафт по рецепту дальше недоступен.

### 3.26 `CFTestRecipeBlueprintUsesZero` (чертёж выцветший сразу, maxUses=0)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintUsesZero`
- Ресурс: любой стек с `stackType: Steel` (например `SheetSteel10`)

Проверки:
1. `Examine` чертежа → `Uses: 0/0` и статус `Выцветший`.
2. Вставить чертёж в верстак, положить ресурсы → рецепт отображается, но `Craft` всегда отключён.

### 3.27 Станция: Патроны (requiredWorkbench)

Покрывает рецепты:
- `CFTestRecipeAmmoPistolBox` → `MagazineBoxPistol`
- `CFTestRecipeAmmoRifleBox` → `MagazineBoxRifle`
- `CFTestRecipeAmmoShotgunBox` → `BoxLethalshot`

Входные данные:
- Верстак: `CFTestWorkbenchAmmo` (встроенные чертежи, `Uses: ∞/∞`, их нельзя достать)
- Ресурсы: `Steel` (4) + `Plastic` (3) (например `SheetSteel10` + `SheetPlastic10`)
- (Опционально) Чертежи для негативных тестов: `CFTestBlueprintAmmoPistolBox`, `CFTestBlueprintAmmoRifleBox`, `CFTestBlueprintAmmoShotgunBox`

Проверки:
1. Открыть UI верстака и убедиться, что нужные чертежи уже есть в `Recipe book`, `Remove` неактивна, uses отображаются как `∞/∞`.
2. Положить ресурсы в `Storage` и скрафтить каждый рецепт; повторить крафт любого рецепта несколько раз  uses не должны уменьшаться и чертёж не должен "выцветать".
3. (Опционально) Попробовать вставить любой из этих чертежей в `CFTestWorkbench`  чертёж не должен приниматься; в `CFTestWorkbenchAmmo`  должен отклоняться как duplicate.

### 3.28 Станция: Броня (requiredWorkbench)

Покрывает рецепты:
- `CFTestRecipeArmorBasic` → `ClothingOuterArmorBasic`
- `CFTestRecipeArmorBasicSlim` → `ClothingOuterArmorBasicSlim`
- `CFTestRecipeArmorBulletproof` → `ClothingOuterArmorBulletproof`

Входные данные:
- Верстак: `CFTestWorkbenchArmor` (встроенные чертежи, `Uses: ∞/∞`, их нельзя достать)
- Ресурсы: `Steel` (12) + `Cloth` (12) + `Plastic` (2) (например `SheetSteel10` x2 + `MaterialCloth10` x2 + `SheetPlastic10`)
- Инструмент: `Welder` (для `CFTestRecipeArmorBulletproof`)
- (Опционально) Чертежи для негативных тестов: `CFTestBlueprintArmorBasic`, `CFTestBlueprintArmorBasicSlim`, `CFTestBlueprintArmorBulletproof`

Проверки:
1. Открыть UI и убедиться, что чертежи уже в `Recipe book`, `Remove` неактивна, uses  `∞/∞`.
2. Скрафтить `CFTestRecipeArmorBasic` и `CFTestRecipeArmorBasicSlim`  расходуются только стеки.
3. Скрафтить `CFTestRecipeArmorBulletproof`  требуется `Welder`, но он не расходуется; uses чертежа не меняются.
4. (Опционально) Попробовать вставить любой из этих чертежей в `CFTestWorkbench`  чертёж не должен приниматься; в `CFTestWorkbenchArmor`  duplicate.

### 3.29 Станция: Огнестрельное оружие (requiredWorkbench)

Покрывает рецепты:
- `CFTestRecipeGunPistolMk58` → `WeaponPistolMk58`
- `CFTestRecipeGunRifleAk` → `WeaponRifleAk`
- `CFTestRecipeGunShotgunKammerer` → `WeaponShotgunKammerer`

Входные данные:
- Верстак: `CFTestWorkbenchFirearms` (встроенные чертежи, `Uses: ∞/∞`, их нельзя достать)
- Ресурсы: `Steel` (15) + `Plastic` (8) (например `SheetSteel10` x2 + `SheetPlastic10`)
- Инструменты: `Welder`, `Screwdriver`
- (Опционально) Чертежи для негативных тестов: `CFTestBlueprintGunPistolMk58`, `CFTestBlueprintGunRifleAk`, `CFTestBlueprintGunShotgunKammerer`

Проверки:
1. Открыть UI и убедиться, что чертежи уже в `Recipe book`, `Remove` неактивна, uses  `∞/∞`.
2. Скрафтить каждый рецепт и убедиться: оружие создаётся, стеки расходуются, инструменты остаются в `Storage`, uses чертежа не меняются.
3. (Опционально) Попробовать вставить любой из этих чертежей в `CFTestWorkbench`  чертёж не должен приниматься; в `CFTestWorkbenchFirearms`  duplicate.

### 3.30 Станция: Оружие ближнего боя (requiredWorkbench)

Покрывает рецепты:
- `CFTestRecipeMeleeCombatKnife` → `CombatKnife`
- `CFTestRecipeMeleeKukriKnife` → `KukriKnife`
- `CFTestRecipeMeleeSurvivalKnife` → `SurvivalKnife`

Входные данные:
- Верстак: `CFTestWorkbenchMelee` (встроенные чертежи, `Uses: ∞/∞`, их нельзя достать)
- Ресурсы: `Steel` (8) + `Cloth` (1) (например `SheetSteel10` + `MaterialCloth10`)
- (Опционально) Чертежи для негативных тестов: `CFTestBlueprintMeleeCombatKnife`, `CFTestBlueprintMeleeKukriKnife`, `CFTestBlueprintMeleeSurvivalKnife`

Проверки:
1. Открыть UI и убедиться, что чертежи уже в `Recipe book`, `Remove` неактивна, uses  `∞/∞`.
2. Скрафтить каждый рецепт  расходуются только стеки; uses чертежа не меняются.
3. (Опционально) Попробовать вставить любой из этих чертежей в `CFTestWorkbench`  чертёж не должен приниматься; в `CFTestWorkbenchMelee`  duplicate.

### 3.31 Станция: Мастерская (одежда) (requiredWorkbench)

Покрывает рецепты:
- `CFTestRecipeClothingBootsWork` → `ClothingShoesBootsWork`
- `CFTestRecipeClothingBootsWinter` → `ClothingShoesBootsWinter`
- `CFTestRecipeClothingGlovesLeather` → `ClothingHandsGlovesLeather`

Входные данные:
- Верстак: `CFTestWorkbenchWorkshop` (встроенные чертежи, `Uses: ∞/∞`, их нельзя достать)
- Ресурсы: `Cloth` (9) + `Plastic` (2) (например `MaterialCloth10` + `SheetPlastic10`)
- (Опционально) Чертежи для негативных тестов: `CFTestBlueprintClothingBootsWork`, `CFTestBlueprintClothingBootsWinter`, `CFTestBlueprintClothingGlovesLeather`

Проверки:
1. Открыть UI и убедиться, что чертежи уже в `Recipe book`, `Remove` неактивна, uses  `∞/∞`.
2. Скрафтить каждый рецепт  расходуются только стеки; uses чертежа не меняются.
3. (Опционально) Попробовать вставить любой из этих чертежей в `CFTestWorkbench`  чертёж не должен приниматься; в `CFTestWorkbenchWorkshop`  duplicate.

### 3.32 Станция: Химия (лекарства) (requiredWorkbench)

Покрывает рецепты:
- `CFTestRecipeChemPillBicaridine` → `PillBicaridine` (требует `Bicaridine 10u`)
- `CFTestRecipeChemPillDermaline` → `PillDermaline` (требует `Dermaline 10u`)
- `CFTestRecipeChemPillHyronalin` → `PillHyronalin` (требует `Hyronalin 10u`)

Входные данные:
- Верстак: `CFTestWorkbenchChemistry` (встроенные чертежи, `Uses: ∞/∞`, их нельзя достать)
- Растворы: `SyringeBicaridine` / `SyringeDermaline` / `SyringeHyronalin` (или любой контейнер с нужным реагентом  `10u`)
- (Опционально) Чертежи для негативных тестов: `CFTestBlueprintChemPillBicaridine`, `CFTestBlueprintChemPillDermaline`, `CFTestBlueprintChemPillHyronalin`

Проверки:
1. Открыть UI и убедиться, что чертежи уже в `Recipe book`, `Remove` неактивна, uses  `∞/∞`.
2. Вставить соответствующий шприц в `Storage`, скрафтить таблетку и убедиться, что объём реагента уменьшается на `10u`.
3. Повторить крафт несколько раз  uses чертежа не меняются.
4. (Опционально) Попробовать вставить любой из этих чертежей в `CFTestWorkbench`  чертёж не должен приниматься; в `CFTestWorkbenchChemistry`  duplicate.

---

## 4) Верстак: демо-набор (cf_crafting_recipes.yml)

### 4.1 `CFRecipeTestItem` (stack → stack, тест merge в контейнере)

Входные данные:
- Верстак: `CFWorkbenchGeneral` (или `CFTestWorkbench`)
- Чертёж: `CFBlueprintTestItem`
- Ресурс: `Steel` (2)

Проверки:
1. Скрафтить `SheetSteel1`.
2. Повторить крафт ещё раз.
3. Проверить, что результаты **объединяются друг с другом** (оба имеют `CFCraftedFromRecipeComponent` с одним `RecipeId`), но не обязаны объединяться с “обычными” стеками стали без этого компонента.

### 4.2 `CFRecipeWeaponExample` (requiredWorkbench + protoId + tools + condition + disassemble proto return)

Входные данные:
- Верстак: **строго** `CFWorkbenchWeapon`
- Чертёж: `CFBlueprintWeaponExample`
- Ресурсы: `Steel` (5)
- Ингредиент по protoId: `WeaponPartExample` ×2
- Инструменты: `Welder`, `Screwdriver`
- (Опционально) защита глаз: `ClothingHeadHatWelding`

Проверки:
1. Выполнить крафт → получить `WeaponExample`.
2. Проверить `condition` (как в 3.7).
3. Проверить disassemble:
   - выбрать `CFRecipeWeaponExample`, разобрать `WeaponExample` в UI,
   - убедиться, что возвращаются `WeaponPartExample` (шанс = `disassembleChance: 0.5` на каждый),
   - убедиться, что возвращаются стеки стали (также по шансу).

### 4.3 `CFRecipeParentKnifeDemo` (allowDerived=true)

Входные данные:
- Верстак: `CFWorkbenchGeneral` (или `CFTestWorkbench`)
- Чертёж: `CFBlueprintParentKnifeDemo`
- Ингредиент: `CFCraftKnifeBaseDemo` **или** `CFCraftKnifeVariantDemo`

Проверки:
1. Убедиться, что подходят и база, и наследник.
2. Скрафтить `CFCraftKnifeProductDemo`.

### 4.4 `CFRecipeExactKnifeDemo` (exact only)

Входные данные:
- Чертёж: `CFBlueprintExactKnifeDemo`
- Ингредиенты: `CFCraftExactBaseDemo` (должен подходить), `CFCraftExactVariantDemo` (не должен)

Проверки:
1. Подтвердить, что наследник не засчитывается.

### 4.5 `CFRecipeMultiKnifeDemo` (многоуровневое наследование)

Входные данные:
- Чертёж: `CFBlueprintMultiKnifeDemo`
- Ингредиенты: любой из `CFCraftMultiBaseDemo` / `CFCraftMultiChildDemo` / `CFCraftMultiGrandchildDemo`

Проверки:
1. Подтвердить, что подходят и дети, и внуки при `allowDerived=true`.

### 4.6 `CFRecipeMultiParentKnifeDemo` (несколько родителей)

Входные данные:
- Чертёж: `CFBlueprintMultiParentKnifeDemo`
- Ингредиент: `CFCraftMultiParentChildDemo` (имеет несколько parents)

Проверки:
1. Подтвердить, что совпадение проходит по одному из родителей.

### 4.7 `CFRecipeMultiParentRifleDemo` (allowDerived + массив parents на “реальных” базах)

Входные данные:
- Чертёж: `CFBlueprintMultiParentRifleDemo`
- Ингредиент: `CFCraftMultiParentRifleDemo`

Проверки:
1. Подтвердить, что матчится по parent-цепочке при `allowDerived=true`.

### 4.8–4.10 Purity тесты (этанол)

`CFRecipeSolutionAnyEthanol`
- Чертёж: `CFBlueprintSolutionAnyEthanol`
- Контейнер: любой с `Ethanol` ≥ `10u` (например `CFSolutionTestBottleMixed`, даже если “грязный”)

`CFRecipeSolutionEthanol50`
- Чертёж: `CFBlueprintSolutionEthanol50`
- Контейнер: `CFSolutionTestBottlePure` (должен пройти), `CFSolutionTestBottleDiluted` (должен провалиться)

`CFRecipeSolutionEthanol80`
- Чертёж: `CFBlueprintSolutionEthanol80`
- Контейнер: `CFSolutionTestBottlePure` (должен пройти)

Проверки для всех:
1. По общему шаблону убедиться, что кнопка `Craft` активна только когда purity удовлетворяет.
2. Убедиться, что после крафта с раствора списывается нужный объём реагента.

---

## 5) Общий шаблон теста light crafting (CFLightCraftingRecipe)

1. Заспавнить два предмета-ингредиента (см. разделы 1.5–1.6).
2. Убедиться, что **оба** имеют компонент `CFCraftable` (в тестовом пакете это гарантировано).
3. Положить один предмет на землю (target).
4. Взять второй предмет в активную руку (used).
5. Использовать предмет из руки на target (InteractUsing) и дождаться DoAfter (`step.time`).
6. Проверить:
   - какие ингредиенты удалились/сохранились (по `keepFirst/keepSecond`),
   - списание из стека (по `amountFirst/amountSecond`),
   - результаты заспавнились на позиции target.
7. (Опционально) отменить DoAfter движением/уроном → крафт должен отмениться без расхода.

---

## 6) Light crafting: тестовый пакет (cf_test_crafting.yml)

### 6.1 `CFTestLightRecipeSimple` (exact=true, оба расходуются)

Входные данные:
- `CFTestLightRod` + `CFTestLightSteel`

Проверки:
1. По шаблону light crafting получить `CFTestResultBasic`.
2. Убедиться: оба ингредиента исчезли.

### 6.2 `CFTestLightRecipeKeepFirst` (keepFirst=true)

Входные данные:
- `CFTestLightWrench` (в руке) + `CFTestLightRod` (target)

Проверки:
1. Ключ сохраняется, стержень исчезает, появляется `CFTestResultTool`.

### 6.3 `CFTestLightRecipeKeepSecond` (keepSecond=true)

Входные данные:
- `CFTestLightRod` (в руке) + `CFTestLightWrench` (target)

Проверки:
1. Сохраняется target (ключ), исчезает used (стержень).

### 6.4 `CFTestLightRecipeStackConsume` (amountFirst/amountSecond > 1)

Входные данные:
- `CFTestLightSteelStack` (10) + `CFTestLightGlassStack` (10)

Проверки:
1. После крафта: сталь уменьшается на 3, стекло на 2, появляется `CFTestResultStack`.

### 6.5 `CFTestLightRecipeDerived` (exactFirst=false)

Входные данные:
- Вариант A: `CFTestLightItemA` + `CFTestLightItemB`
- Вариант B: `CFTestLightItemAChild` + `CFTestLightItemB`

Проверки:
1. Оба варианта должны сработать → `CFTestResultDerived`.

### 6.6 `CFTestLightRecipeExact` (exactFirst=true)

Входные данные:
- Позитив: `CFTestLightItemA` + `CFTestLightGlass`
- Негатив: `CFTestLightItemAChild` + `CFTestLightGlass`

Проверки:
1. Срабатывает только с `CFTestLightItemA` (наследник не подходит).

### 6.7 `CFTestLightRecipeMultiResult` (несколько результатов)

Входные данные:
- `CFTestLightSteel` + `CFTestLightGlass`

Проверки:
1. Должно появиться **два** результата: `CFTestResultBasic` и `CFTestResultMultiple`.

### 6.8 `CFTestLightRecipeTagMatch` (firstIsTag/secondIsTag)

Входные данные:
- `CFTestLightTaggedMetal` + `CFTestLightTaggedSheet`

Проверки:
1. Матчинг происходит по тегам `Metal` и `Sheet`, появляется `CFTestResultBasic`.

### 6.9 `CFTestLightRecipeTagPlusProto` (tag + proto)

Входные данные:
- `CFTestLightTaggedMetal` (имеет тег `CFTestTag`) + `CFTestLightItemB`

Проверки:
1. Матчинг первого ингредиента идёт по тегу `CFTestTag`, второго — по protoId.

### 6.10 `CFTestLightRecipeLongTime` (DoAfter time=5)

Входные данные:
- `CFTestLightScrewdriver` + `CFTestLightItemB`

Проверки:
1. Дождаться 5 секунд → получить `CFTestResultTool`, отвёртка сохранится.
2. Отменить крафт движением → результата быть не должно.

### 6.11 `CFTestLightRecipeSwappable` (swapped порядок)

Входные данные:
- Вариант A: `CFTestLightItemA` (в руке) на `CFTestLightItemB` (target)
- Вариант B: `CFTestLightItemB` (в руке) на `CFTestLightItemA` (target)

Проверки:
1. Оба порядка должны сработать.

---

## 7) Light crafting: демо-набор (cf_light_recipes.yml)

Важно: light crafting в коде требует компонент `CFCraftable` **на обоих** предметах.
Сейчас в репозитории `CFCraftable` выдан в основном тестовым сущностям (`CFTestLight*`, `CFCraftRodMetal`, `CFSkinsKitTest`).

### 7.1 `CFLightRecipeKitRodMulti` (kit + multi results)

Входные данные:
- `CFSkinsKitTest` + `CFCraftRodMetal`

Проверки:
1. Крафт даёт два результата: `Spear` и `SpearReinforced`.
2. Kit сохраняется.

### 7.2 `CFLightRecipeKitWood` (kit + второй ингредиент)

Входные данные:
- `CFSkinsKitTest` + `CFCraftWoodPlank`

Проверки:
1. Kit сохраняется, появляется `BaseBallBat`.

### 7.3 `CFLightRecipeExample` и `CFLightRecipeWithKit` (если нужно)

Эти рецепты используют ингредиенты (`ClothScrap`, `GlassSheet`, `MetalRod`), которые **могут не иметь** `CFCraftable`.
Если нужно покрыть их вручную:
1. Заспавнить требуемые сущности.
2. Через инструменты дебага (VV/админ) временно добавить им компонент `CFCraftable`.
3. Выполнить тест по шаблону (раздел 5).

---

## 8) Проверка Examine-описаний (Blueprints и Skins kits)

### 8.1 Blueprint Examine (`CFBlueprintSystem`)

1. Заспавнить любой чертёж (например `CFTestBlueprintStackSteel` или `CFBlueprintWeaponExample`).
2. Взять в руку и Examine.
3. Проверить, что в описании отображаются:
   - требуемый верстак (если есть `requiredWorkbench`),
   - ограничения по департаменту/должности,
   - список ингредиентов,
   - результат и количество.

### 8.2 Skins kit Examine (`CFSkinsKitSystem`)

1. Заспавнить `CFSkinsKitTest`.
2. Examine в деталях.
3. Проверить, что в тексте перечислены все `CFLightCraftingRecipe`, где kit сохраняется (`keepFirst/keepSecond=true`), и показаны пары “ингредиент → результат”.

---

## 9) Дополнительные ветки кода (если хочешь 100% покрытие)

В CF Crafting есть две ветки доступа, которые раньше не покрывались тестовыми `_Forge` прототипами:
- `recipeWhitelist` у `CFCraftingRecipe` (альтернатива `recipeItem`)
- `workbenchWhitelist` у `CFCraftingRecipe` (альтернатива `requiredWorkbench`)

Ниже 2 конкретных теста, которые покрывают эти ветки (прототипы уже добавлены в `Resources/Prototypes/_Forge/Test/cf_test_crafting.yml`).

### 9.1 `recipeWhitelist` (разблокировка рецептов через whitelist на сущностях в книге рецептов)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертежи: `CFTestBlueprintWhitelistKey` и `CFTestBlueprintWhitelistKeyB` (имеют тег `CFTestBlueprintWhitelistKey`)
- Ресурсы: `SheetSteel10` (для `Steel`) и `SheetGlass10` (для `Glass`)

Проверки:
1. Открыть `CFTestWorkbench` без вставленных чертежей → убедиться, что рецептов `CFTestRecipeWhitelistUnlockedA/B` **нет** в списке.
2. Вставить `CFTestBlueprintWhitelistKey` → должен появиться **только** `CFTestRecipeWhitelistUnlockedA`.
3. Вставить `CFTestBlueprintWhitelistKeyB` → должен появиться **только** `CFTestRecipeWhitelistUnlockedB`.
4. Положить `SheetSteel10` и `SheetGlass10` в `Storage` и проверить крафт обоих рецептов.
5. Убедиться, что у каждого рецепта в деталях показывается свой счётчик использований чертежа, и после крафта он уменьшается на 1.

### 9.2 `workbenchWhitelist` (ограничение рецепта через whitelist на верстаке)

Входные данные:
- Верстак: `CFTestWorkbench` (обычный)
- Верстак: `CFTestWorkbenchWhitelistBench` (имеет тег `CFTestWorkbenchWhitelist`)
- Чертёж: `CFTestBlueprintWorkbenchWhitelist`
- Ресурс: `SheetSteel10`

Проверки:
1. Вставить `CFTestBlueprintWorkbenchWhitelist` в `CFTestWorkbench` → убедиться, что рецепт `CFTestRecipeWorkbenchWhitelist` **не появляется**.
2. Переложить этот же чертёж в `CFTestWorkbenchWhitelistBench` → рецепт `CFTestRecipeWorkbenchWhitelist` должен появиться.
3. Положить `SheetSteel10` в `Storage` whitelist-верстака и убедиться, что рецепт крафтится.

---

## 10) CFTagRequirement — проверка инструментов по тегам

`CFTagRequirement` — альтернатива `CFToolRequirement`, которая проверяет наличие предмета с определённым тегом вместо проверки по иерархии прототипов. Это более надёжный способ, так как:
- Работает с abstract прототипами (которые не индексируются в `protoManager`)
- Не зависит от сложных цепочек наследования
- Любой предмет с нужным тегом подойдёт

### 10.1 `CFTestRecipeTagPen` (CFTagRequirement с тегом Pen)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintTagPen`
- Ресурс: `Steel` (2) — например `SheetSteel10`
- Инструмент: любой предмет с тегом `Pen`

Проверки:
1. Вставить чертёж в верстак.
2. Положить `SheetSteel10` в Storage → рецепт не крафтабелен (нет ручки).
3. Положить `Pen` → рецепт крафтабелен.
4. Заменить `Pen` на `CMPen` → рецепт крафтабелен (CMPen наследует тег от Pen).
5. Заменить на `PenCentcom` → рецепт крафтабелен (несмотря на abstract родителей в иерархии!).
6. Заменить на `LuxuryPen` → рецепт крафтабелен.
7. Скрафтить → получить `CFTestResultTagTool`, ручка остаётся в Storage.

### 10.2 `CFTestRecipeTagWrite` (CFTagRequirement с тегом Write)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintTagWrite`
- Ресурс: `Glass` (2) — например `SheetGlass10`
- Инструмент: любой предмет с тегом `Write`

Проверки:
1. Тег `Write` есть у всех ручек, маркеров и других пишущих инструментов.
2. Положить `Pen` → рецепт крафтабелен.
3. Положить `CMPen` → рецепт крафтабелен.
4. Скрафтить → получить `CFTestResultTagTool`.

### 10.3 `CFTestRecipeMultiTag` (несколько CFTagRequirement)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintMultiTag`
- Ресурс: `Steel` (3)
- Инструменты: предмет с тегом `Pen` + предмет с тегом `Screwdriver`

Проверки:
1. Положить только ручку → рецепт не крафтабелен.
2. Положить только отвёртку → рецепт не крафтабелен.
3. Положить оба инструмента → рецепт крафтабелен.
4. Скрафтить → оба инструмента остаются в Storage.

### 10.4 `CFTestRecipeTagPlusTool` (комбинация CFTagRequirement + CFToolRequirement)

Входные данные:
- Верстак: `CFTestWorkbench`
- Чертёж: `CFTestBlueprintTagPlusTool`
- Ресурс: `Steel` (2)
- Инструменты: предмет с тегом `Pen` + `Welder`

Проверки:
1. Положить только ручку → рецепт не крафтабелен.
2. Положить только сварку → рецепт не крафтабелен.
3. Положить оба инструмента → рецепт крафтабелен.
4. Проверить что `PenCentcom` работает как ручка (CFTagRequirement), даже если CFToolRequirement с ним бы не работал.
5. Скрафтить → оба инструмента остаются в Storage.

### 10.5 Сравнение CFTagRequirement vs CFToolRequirement

| Ручка | CFToolRequirement (Pen) | CFTagRequirement (tag: Pen) |
|-------|------------------------|----------------------------|
| `Pen` | ✓ | ✓ |
| `LuxuryPen` | ✓ (parent: Pen) | ✓ |
| `CMPen` | ✓ (parent: Pen) | ✓ |
| `PenCentcom` | ✗ (abstract parents) | ✓ |
| `CyberPen` | ✗ (abstract parents) | ✓ |

**Вывод**: Используйте `CFTagRequirement` когда нужна гибкая проверка по типу инструмента, особенно если есть сложные иерархии с abstract прототипами.
