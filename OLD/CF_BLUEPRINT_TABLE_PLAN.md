# План реализации: «Чертежный стол» (Blueprint Table) + поколения чертежей

## 0) Цель и ограничения

Нужно добавить отдельный стол **«Чертежный стол»**, который работает с **одним “основным” предметом** в слоте (либо чертёж, либо изучаемый предмет) и предоставляет 4 операции:

1. **Восстановление чертежа** (Restore) - тратит ресурсы и восстанавливает **1 использование** (`UsesRemaining + 1`), **нельзя для статуса Faded**.
2. **Копирование чертежа** (Copy) — тратит ресурсы, **уменьшает UsesRemaining оригинала на 1**, создаёт копию.
3. **Изучение предмета** (Study) - тратит ресурсы и с шансом создаёт чертёж по предмету (предмет не уничтожается).
4. **Ремонт чертежа** (Repair) - позволяет поднять **Faded** чертёж (вернуть 1 использование) за более дорогие ресурсы.

Дополнительно:
- Добавить **поколение чертежа** (Gen 0..3) в компонент чертежа.
- **Gen 3**: максимум **1 использование** и **нельзя** Repair/Restore (и логично запретить дальнейшее Copy).
- В будущем поколение планируется использовать для качества результатов — желательно заложить точку расширения уже сейчас, но без лишнего усложнения/нагрузки.

Ключевой нефункциональный критерий: **не ухудшить производительность** при сценарии “100 игроков открыли 100 интерфейсов”.

---

## 1) Текущее состояние CF Crafting (важные узлы)

### 1.1 Workbench/крафт

- Серверная логика: `Content.Server/_Forge/Crafting/CFWorkbenchSystem.cs`
  - Держит 2 контейнера: storage (ресурсы) и recipeBook (чертежи).
  - Считает доступные сущности через `GetAvailableEntities()` из `CFSharedCraftingSystem`.
  - Отдаёт состояние UI через BUI (`CFWorkbenchUiState`), **детальные requirement-progress — только для выбранного рецепта** (оптимизация).
  - Тратит использование чертежа в `ConsumeBlueprintUse()`.
  - Вставка встроенных чертежей из `CFWorkbenchComponent.BuiltinBlueprints`: выставляет `InfiniteUses=true` и `LockedInWorkbench=true`.

- Общая логика фильтрации рецептов: `Content.Shared/_Forge/Crafting/CFSharedCraftingSystem.cs`
  - `CheckWorkbenchAccess()`, `CheckRecipeBookAccess()`, `CheckRequirements()`.
  - `CheckRecipeBookAccess()` требует, чтобы `CFBlueprintComponent.Blueprint` совпадал с `recipe.ID`.

### 1.2 Чертежи (blueprints)

- Компонент: `Content.Shared/_Forge/Crafting/Components/CFBlueprintComponent.cs`
  - `Blueprint` (ProtoId рецепта), `InfiniteUses`, `LockedInWorkbench`, `MaxUses` (default 12), `UsesRemaining` (default -1 = “полный”).

- Сервер: `Content.Server/_Forge/Crafting/CFBlueprintSystem.cs`
  - На `ComponentInit`: нормализует `MaxUses` и `UsesRemaining`.
  - В `ExaminedEvent` показывает описание рецепта + uses + “Выцветший” при `UsesRemaining==0`.

### 1.3 Маппинг «предмет -> рецепт»

- `Content.Shared/_Forge/Crafting/Components/CFCraftedFromRecipeComponent.cs`
  - На результат крафта ставится `RecipeId`, чтобы дизассембл и “определение источника” были детерминированными.

Это полезный крючок для детерминированности (например, для дизассембла и учёта происхождения предмета).
Для `Study item` в «Чертежном столе» он **не используется напрямую**: изучаемость предметов задаётся отдельным opt-in компонентом со списком возможных чертежей, чтобы избежать неоднозначностей.

---

## 2) Новые данные: Generation у чертежей

### 2.1 Изменения компонента `CFBlueprintComponent`

Добавить поле:
- `Generation` (`int`, `DataField`, default `0`), диапазон **0..3** (кламп на init).

Инварианты:
- `MaxUses >= 0`, `UsesRemaining` в диапазоне `[0..MaxUses]` (как сейчас).
- `Faded` определяется как: `!InfiniteUses && UsesRemaining == 0`.
- Для **Gen 3**: запретить операции Repair/Restore/Copy (см. ниже).

Отображение:
- `Examine`: добавить строку "Поколение: Gen X".
- UI workbench: опционально расширить отображение чертежей в recipeBook (если нужно видеть Gen прямо в верстаке).

Миграция существующих чертежей:
- Все существующие прототипы чертежей, где поле `generation` не задано, автоматически будут **Gen 0** (default).
- При необходимости любой чертёж может явно задавать `generation: 1/2/3` в прототипе (например, для тестов/особых предметов).

### 2.2 Правило max-uses при копировании

Нужно зафиксировать однозначное правило, чтобы поведение было предсказуемым при `MaxUses != 12`.

Рекомендованное правило (соответствует описанию “Gen3 всегда 1”):
- При копировании:
  - `newGen = sourceGen + 1`
  - если `newGen >= 3` → `newGen = 3` и `newMaxUses = 1`
  - иначе `newMaxUses = max(1, floor(source.MaxUses / 2))`
  - `newUsesRemaining = newMaxUses`

Оригинал:
- `sourceUsesRemaining` декрементится на 1 **только при успешном завершении** Copy-операции.

Запреты:
- Нельзя копировать, если `source.InfiniteUses == true` (иначе бесконечная дюпа).
- Нельзя копировать, если `sourceUsesRemaining <= 0` (Faded / без uses).
- Нельзя копировать, если `sourceGen >= 3`.

---

## 3) Новый объект: «Чертежный стол»

### 3.1 Прототип и компоненты (EntityPrototype)

Создать новый прототип стола, по стилю `CFWorkbenchBase`:
- `ContainerContainer`:
  - `cf_blueprint_table_slot: !type:ContainerSlot` (ровно 1 основной предмет)
  - `cf_blueprint_table_storage: !type:Container` (ресурсы/материалы для операций; предметы должны быть **достающиеся**)
- `UserInterface` + `ActivatableUI (singleUser: true)`
- Новый компонент, например `CFBlueprintTableComponent`

Почему `singleUser: true`:
- резко упрощает гонки (один пользователь, один предмет в слоте, одна операция DoAfter).
- снижает сетевой шум (не надо синхронизировать “кто сейчас смотрит” между несколькими).

### 3.2 `CFBlueprintTableComponent` (Shared)

Данные компонента (предлагаемый минимум):
- `SlotContainerId` (string) — где лежит основной предмет.
- `StorageContainerId` (string) — где лежат ресурсы (обязателен, т.к. операции требуют ресурсы).
- `StorageWhitelist` (EntityWhitelist, optional) — что можно положить в ресурсы (по аналогии с `CFWorkbenchComponent.StorageWhitelist`).
- Конфиг операций:
  - `RestoreRequirements: List<CFCraftRequirement>`
  - `CopyRequirements: List<CFCraftRequirement>`
  - `StudyRequirements: List<CFCraftRequirement>`
  - `RepairRequirements: List<CFCraftRequirement>`
  - `StudyBaseChance: float` (0..1)
  - (опционально) множители/таблица шансов/стоимости по поколению

Почему требования лучше хранить data-driven (в компоненте или prototype-объектах):
- баланс будет меняться - прототипы править проще и безопаснее, чем код.

### 3.3 `CFBlueprintStudySourceComponent` (Shared, на изучаемых предметах)

Нужно добавить отдельный компонент, который вешается на **любой изучаемый предмет** и делает Study опциональным (opt-in).

Данные компонента (предлагаемый минимум):
- `StudyBlueprints: List<EntProtoId>` - список **чертежей (entity prototypes)**, которые можно получить при изучении предмета.
  - При Study выбирается **случайный** элемент из списка (равновероятно).
  - Если компонента нет или список пустой - предмет изучить нельзя.
  - Валидация: элементы списка должны быть entity с `CFBlueprintComponent` (при неправильной настройке - popup + отказ Study).

Зачем это нужно:
- полностью решает неоднозначность "один результат -> много рецептов";
- позволяет явно контролировать, какие предметы изучаемы и какие чертежи из них выпадают;
- оставляет пространство для будущей механики "целостности/износа" на изучаемых предметах.

### 3.4 UI/Net (Shared)

Создать новый UI key + messages/state по аналогии с `CFWorkbenchUI.cs`:

**Messages (Client→Server):**
- `SelectOperation(op)` (если справа показывать детали выбранной операции)
- `ExecuteOperation(op)` (Restore/Copy/Study/Repair)
- `InsertHeldItem(intoStorage: bool)` (true = в ресурсы, false = в слот)
- `RemoveItem(NetEntity entity, fromStorage: bool)` (true = из ресурсов, false = из слота)

**State (Server→Client):**
- `NetEntity Table`
- `NetEntity? SlotEntity`
- `SlotItemKind` (None / Blueprint / OtherItem)
- `List<StoredEntry> StorageItems` (ресурсы стола; как минимум `NetEntity`, `Name`, `PrototypeId`, `StackCount`, `CanRemove`)
- Если слот - Blueprint:
  - `BlueprintRecipeId` (string)
  - `BlueprintUsesRemaining`, `BlueprintMaxUses` (int; `-1` для infinite, как в workbench)
  - `BlueprintGeneration` (int)
  - `IsFaded` (bool, вычислимый, но можно послать явно для простоты UI)
- Операции:
  - для каждой операции: `Available` (bool) + `Blockers` (флаги/строка причины)
  - `SelectedOperationRequirementProgress: List<CFRequirementProgress>` (как в workbench — прогресс только для выбранной операции, чтобы не плодить трафик)
  - (для Study) `DisplayedChance` (float) — итоговый шанс, если зависит от чего-то

---

## 4) Серверная логика: `CFBlueprintTableSystem` (Server)

### 4.1 Триггеры обновления UI (важно для perf)

Сделать как у верстака:
- подписки на `EntInsertedIntoContainerMessage` / `EntRemovedFromContainerMessage` для slot/storage контейнеров → поставить стол в очередь на UI update.
- В `Update()` обработать очередь и отправить `SetUiState()` только активному пользователю.
- Не пересчитывать состояние каждый кадр.

### 4.2 Определение “контекста” слота

При построении state:
- если слот пуст → операции недоступны, UI показывает “Вставьте чертёж/предмет”.
- если слот содержит `CFBlueprintComponent` → режим “Blueprint”.
- иначе → режим “Study item”.

### 4.3 Общая проверка ресурсов

Использовать уже существующие `CFCraftRequirement`:
- `availableEntities` — содержимое `StorageContainerId`.
- Проверки:
  - `req.CheckRequirement()` для каждого требования
  - Для UI: `GetRequirementProgress()` (как в `CFSharedCraftingSystem`) для выбранной операции
- На успешном выполнении операции:
  - вызвать `req.PostCraft()` чтобы списать ресурсы.

### 4.4 Операции (правила)

#### 4.4.1 Restore blueprint
Требования:
- в слоте blueprint
- `!InfiniteUses`
- `Generation < 3`
- `UsesRemaining > 0` (т.е. не Faded)
- `UsesRemaining < MaxUses` (иначе Restore не имеет смысла)
- хватает ресурсов

Эффект при успехе:
- `UsesRemaining = min(UsesRemaining + 1, MaxUses)`
Примечание по балансу:
- `RestoreRequirements` должны быть заметно дешевле, чем `RepairRequirements`.

#### 4.4.2 Repair blueprint (для Faded)
Требования:
- в слоте blueprint
- `!InfiniteUses`
- `Generation < 3`
- `UsesRemaining == 0` (Faded)
- хватает ресурсов

Эффект при успехе:
- `UsesRemaining = min(1, MaxUses)` (если MaxUses=0, останется 0)
Примечание по балансу:
- `RepairRequirements` должны быть дороже `RestoreRequirements`, т.к. Repair работает с Faded чертежами.

После repair пользователь сможет делать Restore (поштучно +1) пока не достигнет MaxUses.

#### 4.4.3 Copy blueprint
Требования:
- в слоте blueprint
- `!InfiniteUses`
- `Generation < 3`
- `UsesRemaining > 0`
- хватает ресурсов

Эффект при успехе:
- списать ресурсы
- уменьшить uses оригинала на 1
- создать новый blueprint:
  - `Generation = min(3, source.Generation + 1)`
  - `MaxUses = (newGen == 3) ? 1 : max(1, floor(source.MaxUses / 2))`
  - `UsesRemaining = MaxUses`
  - `InfiniteUses = false`
  - `LockedInWorkbench = false`
  - `Blueprint` (recipe) скопировать как есть
- куда положить копию:
  - приоритет: руки пользователя (если есть место) → иначе на координаты стола (поверх стола); не в контейнер стола.

#### 4.4.4 Study item
Требования:
- в слоте НЕ blueprint
- предмет должен иметь `CFBlueprintStudySourceComponent` со списком `StudyBlueprints`
- список `StudyBlueprints` не пустой
- хватает ресурсов

Шанс:
- `StudyBaseChance` (плюс возможные модификаторы).

Эффект при успехе:
- выбрать случайный blueprint из `StudyBlueprints` и заспавнить его
- если у результата есть `CFBlueprintComponent`:
  - принудительно выставить `Generation = 1`
  - принудительно выставить `InfiniteUses = false` и `LockedInWorkbench = false`
  - автоматически пересчитать `MaxUses` по `Generation` (правило деления на 2; `Gen3 => 1`):
    - `MaxUses = (Generation >= 3) ? 1 : max(1, floor(baseMaxUses / 2^Generation))`, где `baseMaxUses` берётся из прототипа выбранного чертежа
    - `UsesRemaining = MaxUses`
- где появляется созданный чертёж (решено):
  - руки пользователя (если есть место) → иначе на координаты стола (поверх стола); не в контейнер стола.
- что делать с изучаемым предметом (решено):
  - **не уничтожать предмет**; позже заменить на трату “целостности”/износа предмета.
  - Временно (пока нет целостности) баланс/ограничение достигается `StudyRequirements` и шансом.

### 4.5 DoAfter (рекомендация)

Чтобы операции не были мгновенными и чтобы “не списывать при отмене” работало корректно:
- каждая операция запускает `DoAfter` с:
  - `BreakOnMove=true`, `BreakOnDamage=true`, `NeedHand=true`, `BlockDuplicate=true`
- на завершении ещё раз валидируем слот/ресурсы и применяем эффект.

### 4.6 Popup-сообщения и локализация

Нужно заранее определить popup-ы и loc-ключи, чтобы UI/UX был понятным и отладка — быстрой.

Где хранить локализации:
- ключи добавлять в `Resources/Locale/en-US/_Forge/crafting.ftl` (как и остальные CF ключи), либо вынести в отдельный `_Forge/blueprint_table.ftl` (если так удобнее поддерживать).

**UI (окно стола):**
- `cf-blueprint-table-title` — название окна (“Чертежный стол”)
- `cf-blueprint-table-slot-empty` — “Вставьте чертёж или предмет”
- `cf-blueprint-table-storage-title` — “Ресурсы”
- `cf-blueprint-table-operation-restore` / `cf-blueprint-table-operation-copy` / `cf-blueprint-table-operation-study` / `cf-blueprint-table-operation-repair`
- `cf-blueprint-table-operation-disabled` — “Недоступно”
- `cf-blueprint-table-generation` — “Поколение: Gen {$gen}”
- `cf-blueprint-table-uses` — “Использования: {$remaining}/{$max}”
- `cf-blueprint-table-chance` — “Шанс: {$chance}%”

**Причины недоступности операций (для правой панели/tooltip):**
- `cf-blueprint-table-blocked-no-blueprint` — “Нужен чертёж”
- `cf-blueprint-table-blocked-no-study-component` — “Этот предмет нельзя изучить”
- `cf-blueprint-table-blocked-no-resources` — “Недостаточно ресурсов”
- `cf-blueprint-table-blocked-faded` — “Чертёж выцветший”
- `cf-blueprint-table-blocked-not-faded` — “Чертёж не выцветший”
- `cf-blueprint-table-blocked-gen3` — “Чертёж Gen 3 нельзя восстанавливать/ремонтировать/копировать”
- `cf-blueprint-table-blocked-at-max` — “Чертёж уже полностью восстановлен”
- `cf-blueprint-table-blocked-infinite` — “Бесконечные чертежи нельзя копировать”

**Popup-ы (серверные, по действиям игрока):**
- `cf-blueprint-table-popup-no-item` — “В руке нет предмета”
- `cf-blueprint-table-popup-slot-occupied` — “Слот занят”
- `cf-blueprint-table-popup-inserted-slot` — “Предмет помещён в слот”
- `cf-blueprint-table-popup-inserted-storage` — “Предмет помещён в ресурсы”
- `cf-blueprint-table-popup-removed` — “Предмет извлечён”
- `cf-blueprint-table-popup-start` — “Начинаю работу…”
- `cf-blueprint-table-popup-cancelled` — “Действие прервано”
- `cf-blueprint-table-popup-blocked` — “Невозможно: {$reason}”
- `cf-blueprint-table-popup-invalid-study-config` — “Этот предмет настроен неправильно и не может быть изучен”
- `cf-blueprint-table-popup-success-restore` — “Чертёж восстановлен (+1)”
- `cf-blueprint-table-popup-success-repair` — “Чертёж отремонтирован (+1)”
- `cf-blueprint-table-popup-success-copy` — “Создана копия чертежа”
- `cf-blueprint-table-popup-success-study` — “Удалось получить чертёж”
- `cf-blueprint-table-popup-fail-study` — “Не удалось получить чертёж”

---

## 5) Клиентский UI: предлагаемый UX

Цель: минимум “прыгающих” размеров и минимум сетевой болтовни.

### 5.1 Макет окна

Рекомендованный layout (по аналогии с workbench, но проще):

- Левая колонка (узкая):
  - слот (preview и кнопки "вставить из руки / извлечь")
  - блок ресурсов (список предметов в `StorageContainerId` + кнопки "вставить из руки / извлечь")
  - краткая инфа:
    - если blueprint: рецепт, `Gen`, `UsesRemaining/MaxUses`, статус (Faded)
    - если item: название/иконка и "можно/нельзя изучить"
  - список операций (4 кнопки) + краткие причины блокировки

- Правая колонка (широкая):
  - детали выбранной операции:
    - список требований с прогрессом
    - (для Study) отображаемый шанс
  - правая колонка целиком в `ScrollContainer` (и по Y, и по X, если нужно).

### 5.2 Обновление UI без лагов

Следовать текущей модели:
- клиент показывает “Анализ…”/placeholder, если детали выбранной операции ещё не пришли.
- сервер шлёт requirement-progress только для выбранной операции.

---

## 6) Производительность и сеть (100×100 сценарий)

Основные точки:
- UI state формируется **только по событиям**:
  - вставка/извлечение в slot/storage
  - выбор операции
  - завершение операции
- Размер состояния маленький:
  - 1 слот + список ресурсов (как у верстака) + 4 булевых доступности + (progress требований только одной операции).
- Study не требует кэша `result -> recipe`: доступные чертежи задаются `CFBlueprintStudySourceComponent` прямо на предмете.
- `singleUser: true`:
  - нет конфликтов “2 игрока одновременно списали ресурсы”
  - проще держать один `ActiveUser` (как `GetActiveUiUser()` у верстака).

---

## 7) Тестовые прототипы и сценарии (после реализации)

Добавить в `_Forge/Test` набор прототипов:
- `CFTestBlueprintTable` (сам стол).
- Несколько “операционных” конфигураций:
  - дешёвый Restore/Repair (например, 1×Steel)
  - Copy (например, 2×Steel)
  - Study (например, 3×Steel, шанс 100% для теста + отдельный вариант с 0%/50%)
- Тестовые предметы для Study:
  - предмет с `CFBlueprintStudySourceComponent` и 1 чертежом
  - предмет с `CFBlueprintStudySourceComponent` и несколькими чертежами (проверить random)
  - предмет без компонента (Study недоступен, показывается причина/tooltip + popup при попытке)
- Набор blueprint-предметов с разными `MaxUses` и `UsesRemaining`, чтобы проверить:
  - Gen0 с 5/12 → copy → Gen1 6/6, оригинал 4/12
  - Gen1 → copy → Gen2 3/3
  - Gen2 → copy → Gen3 1/1
  - что чертёж после Copy/Study появляется в руках или на столе (не в контейнере стола)
  - что Study не уничтожает предмет (пока нет механики целостности)
  - что Study создаёт чертёж `Generation = 1`
  - что `MaxUses`/`UsesRemaining` у Study-чережта пересчитаны по `Generation` (например, базовые 12 => 6 для Gen1)
  - что Restore даёт +1 (не до max), недоступен на Faded и недоступен при `UsesRemaining == MaxUses`
  - что Repair работает только на Faded и тоже даёт +1, но требует другие (более дорогие) ресурсы
  - запреты Repair/Restore/Copy на Gen3
  - Faded → Repair → (опционально) Restore

В `CF_CRAFTING_TEST_SCENARIO.md` добавить отдельный раздел:
- “Blueprint Table: Restore/Copy/Study/Repair”
- шаги с ожидаемым результатом для каждого edge-case.

---

## 8) Этапы внедрения (пошагово)

1. **Данные чертежей**
   - Добавить `Generation` в `CFBlueprintComponent`, кламп на init.
   - Обновить `CFBlueprintSystem` examine (Gen + текущая логика uses/faded).
   - Добавить `CFBlueprintStudySourceComponent` (список `StudyBlueprints`) для опционального Study на предметах.
2. **Shared UI**
   - Добавить `CFBlueprintTableUiKey`, `Messages`, `State` в `Content.Shared/_Forge/Crafting/UI`.
3. **Компонент и прототип**
   - Создать `CFBlueprintTableComponent` (shared), прототип стола + контейнеры + UI.
4. **Серверный системный слой**
   - `CFBlueprintTableSystem`:
     - вставка/извлечение предмета
     - построение UI state
     - DoAfter + применение эффектов операций + списание требований
     - Study через `CFBlueprintStudySourceComponent` (random blueprint из списка)
5. **Клиентский UI**
   - `CFBlueprintTableBui` + `CFBlueprintTableWindow.xaml/.cs`
   - фиксированные размеры, scroll у правой части.
6. **Тестовые прототипы + сценарии**
   - Добавить YAML прототипы для тестов.
   - Дописать сценарии в `CF_CRAFTING_TEST_SCENARIO.md`.
7. **Ручная проверка**
   - быстрый прогон сценария в игре: copy цепочка Gen0→Gen3, restore/repair, study успех/провал.

8. **Локализации и popup-ы**
   - добавить ключи для UI/tooltip/popup (см. раздел про локализацию)
   - убедиться, что сообщения используются консистентно (успех/ошибка/недоступно)

---

## 9) Вопросы для уточнения (лучше решить заранее)

1. **Study item: предмет должен уничтожаться?**
   - Рекомендация: уничтожать при попытке (успех/провал), иначе это бесконечный принтер чертежей.
   - Решение: Сейчас предмет **не уничтожается**; в будущем будет тратиться целостность/износ при изучении. Изучаемость предметов — только через `CFBlueprintStudySourceComponent`.
2. **Copy: можно ли копировать чертёж с `InfiniteUses`?**
   - Рекомендация: нет (иначе дюп без ограничений).
   - Решение: Нет, нельзя.
3. **Gen3 max-uses при нестандартном `MaxUses`:**
   - Рекомендация: Оставляем жёстко `Gen3 => MaxUses=1` (как в описании) или делаем “деление на 2^gen” (Gen3 может быть >1)?
   - Решение: Gen3 не должен быть больше 1. Остальные gen делаются делением на 2.
4. **Где появляется скопированный/изученный чертёж:**
   - Рекомендация: руки пользователя приоритетом? или всегда в контейнере стола?
   - Решение: Он должен появляться либо в руках, если есть место, либо поверх стола (не в контейнере стола)

5. **Study и неоднозначность (несколько рецептов/чертежей для одного предмета):**
   - Решение: не пытаться выводить рецепт из результата; Study доступен только на предметах с `CFBlueprintStudySourceComponent`. Если `StudyBlueprints` содержит несколько чертежей — выбирать случайный.
