# CF Blueprint Table (Forge) — список ID и полный сценарий тестирования

Документ покрывает систему **Blueprint Table** — стол для работы с чертежами:
- **Restore**: восстановление одного использования частично истраченного чертежа
- **Copy**: копирование чертежа (с увеличением поколения)
- **Study**: изучение предмета для получения нового чертежа
- **Repair**: восстановление полностью выцветшего чертежа (даёт 1 использование)

---

## 0) Предпосылки

1. **Тестируй не ghost-ом**. Blueprint Table требует наличие рук для работы с предметами.
2. Для действий вида **«заспавнить id …»** используй админ-меню спавна сущностей по **Prototype ID**.
3. Для вставки предметов в стол:
   - Откройте UI стола
   - Возьмите предмет в активную руку
   - Нажмите **Insert** → **Main Slot** для чертежей/источников изучения
   - Нажмите **Insert** → **Storage** для инструментов и расходников

---

## 1) Список существующих ID (Blueprint Table)

### 1.1 Blueprint Table (entity prototypes, можно спавнить)

Из `Resources/Prototypes/_Forge/Entities/Structures/cf_blueprint_table.yml`:
- `CFBlueprintTable` — базовый стол (studyBaseChance: 0.7)

Тестовые (из `Resources/Prototypes/_Forge/Test/cf_test_blueprint_table.yml`):
- `CFTestBlueprintTable` — ускоренные операции, studyBaseChance: 0.9
- `CFTestBlueprintTableGuaranteed` — 100% шанс изучения
- `CFTestBlueprintTableNoStudy` — 0% шанс изучения (для негативных тестов)

### 1.2 Blueprint Operations (prototype IDs, не entity)

Стандартные (из `Resources/Prototypes/_Forge/Entities/Structures/cf_blueprint_operations.yml`):
- `CFBlueprintRestore` — 3 сек, требует: Pen
- `CFBlueprintCopy` — 5 сек, требует: Paper (1), Pen
- `CFBlueprintStudy` — 10 сек, требует: Paper (2), Multitool, Pen
- `CFBlueprintRepair` — 8 сек, требует: Paper (1), SheetPlastic1 (1), Pen

Тестовые (ускоренные, из `Resources/Prototypes/_Forge/Test/cf_test_blueprint_table.yml`):
- `CFTestBlueprintRestore` — 1 сек
- `CFTestBlueprintCopy` — 1 сек
- `CFTestBlueprintStudy` — 2 сек
- `CFTestBlueprintRepair` — 1 сек

### 1.3 Источники для изучения (entity prototypes с CFBlueprintStudySourceComponent)

Тестовые (из `Resources/Prototypes/_Forge/Test/cf_test_blueprint_table.yml`):
- `CFTestStudySourceBasic` — даёт `CFTestBlueprintStackSteel`
- `CFTestStudySourceMultiple` — случайно даёт один из нескольких чертежей
- `CFTestStudySourceRare` — даёт `CFTestBlueprintComplex`
- `CFTestStudySourceWeapon` — даёт `CFTestBlueprintMeleeCombatKnife`

### 1.4 Тестовые чертежи с разными Generation/Uses

Тестовые (из `Resources/Prototypes/_Forge/Test/cf_test_blueprint_table.yml`):

**Generation 0 (оригинал):**
- `CFTestBlueprintGen0Full` — 12/12 uses
- `CFTestBlueprintGen0Partial` — 6/12 uses (можно Restore)
- `CFTestBlueprintGen0Faded` — 0/12 uses (можно Repair)

**Generation 1 (копия первого уровня):**
- `CFTestBlueprintGen1Full` — 6/6 uses
- `CFTestBlueprintGen1Partial` — 3/6 uses (можно Restore)
- `CFTestBlueprintGen1Faded` — 0/6 uses (можно Repair)

**Generation 2 (копия второго уровня):**
- `CFTestBlueprintGen2Full` — 3/3 uses
- `CFTestBlueprintGen2Partial` — 1/3 uses (можно Restore)
- `CFTestBlueprintGen2Faded` — 0/3 uses (можно Repair)

**Generation 3 (финальная копия):**
- `CFTestBlueprintGen3` — 1/1 uses (нельзя Copy/Restore/Repair)
- `CFTestBlueprintGen3Faded` — 0/1 uses (нельзя восстановить)

**Специальные:**
- `CFTestBlueprintInfinite` — бесконечные использования
- `CFTestBlueprintLocked` — заблокирован в верстаке

### 1.5 Вспомогательные сущности

- `CFTestItemNoStudy` — предмет без `CFBlueprintStudySourceComponent` (для негативных тестов)

### 1.6 Инструменты и расходники (стандартные)

- `Pen` — инструмент с качеством Pen (не расходуется)
- `Multitool` — инструмент с качеством Multitool (не расходуется)
- `Paper` — бумага (расходуется)
- `SheetPlastic1` — пластик (расходуется)

### 1.7 Спавнер тестового набора

- `CFTestBlueprintTableSpawner` — спавнит все необходимые предметы для тестирования

---

## 2) Общий шаблон теста операции Blueprint Table

1. **Заспавнить стол** (`CFTestBlueprintTable` или `CFBlueprintTable`).
2. **Открыть UI** стола (использовать/кликнуть по столу).
3. **Заспавнить необходимые предметы**:
   - Чертёж или источник изучения (для Main Slot)
   - Инструменты и расходники (для Storage)
4. **Вставить предметы**:
   - Взять чертёж/источник в руку → Insert → Main Slot
   - Взять инструменты/расходники в руку → Insert → Storage
5. **Проверить UI**:
   - В секции Information отображаются корректные данные (Recipe, Generation, Uses)
   - В секции Operations активна нужная операция
   - Требования (Requirements) показывают корректные счётчики
6. **Выбрать операцию** кликом на соответствующую кнопку.
7. **Нажать Execute**, дождаться DoAfter.
8. **Проверить результат**:
   - Чертёж изменился (uses, generation)
   - Расходники потребились
   - Инструменты остались
   - (Для Copy/Study) новый чертёж появился в руке или на полу

---

## 3) Тестовые сценарии операций

Рекомендуемый быстрый старт:
1. Заспавнить `CFTestBlueprintTableSpawner` — он выдаст всё необходимое.
2. Выполнять тест-кейсы ниже.

### 3.1 Restore: базовый тест восстановления

**Входные данные:**
- Стол: `CFTestBlueprintTable`
- Чертёж: `CFTestBlueprintGen0Partial` (6/12 uses)
- Инструменты: `Pen`

**Проверки:**
1. Вставить чертёж в Main Slot → в Information показывается `Uses: 6/12`.
2. Вставить `Pen` в Storage.
3. Выбрать операцию **Restore** → кнопка Execute активна.
4. Нажать Execute, дождаться DoAfter.
5. Проверить: чертёж теперь `7/12 uses`.
6. Повторить Restore несколько раз → uses увеличивается до 12/12.
7. При достижении 12/12 операция Restore должна стать **недоступной**.

### 3.2 Restore: проверка ограничений

**Входные данные:**
- Стол: `CFTestBlueprintTable`
- Чертежи: `CFTestBlueprintGen0Full` (12/12), `CFTestBlueprintGen0Faded` (0/12), `CFTestBlueprintGen3` (Gen 3), `CFTestBlueprintInfinite`

**Проверки:**
1. Вставить `CFTestBlueprintGen0Full` (полный) → Restore **недоступен** (uses уже максимум).
2. Вставить `CFTestBlueprintGen0Faded` (выцветший) → Restore **недоступен** (нужен Repair).
3. Вставить `CFTestBlueprintGen3` → Restore **недоступен** (Gen 3 нельзя восстанавливать).
4. Вставить `CFTestBlueprintInfinite` → Restore **недоступен** (бесконечные uses).

### 3.3 Repair: восстановление выцветшего чертежа

**Входные данные:**
- Стол: `CFTestBlueprintTable`
- Чертёж: `CFTestBlueprintGen0Faded` (0/12 uses)
- Инструменты: `Pen`
- Расходники: `Paper` (1), `SheetPlastic1` (1)

**Проверки:**
1. Вставить выцветший чертёж → в Information показывается `Uses: 0/12`, статус `Faded`.
2. Вставить `Pen`, `Paper`, `SheetPlastic1` в Storage.
3. Выбрать операцию **Repair** → кнопка Execute активна.
4. Нажать Execute, дождаться DoAfter.
5. Проверить: чертёж теперь `1/12 uses`, статус Faded исчез.
6. Проверить: `Paper` и `SheetPlastic1` потреблены, `Pen` остался.

### 3.4 Repair: проверка ограничений

**Входные данные:**
- Стол: `CFTestBlueprintTable`
- Чертежи: `CFTestBlueprintGen0Partial` (6/12), `CFTestBlueprintGen3Faded` (Gen 3, 0/1), `CFTestBlueprintInfinite`

**Проверки:**
1. Вставить `CFTestBlueprintGen0Partial` (частичный) → Repair **недоступен** (uses > 0).
2. Вставить `CFTestBlueprintGen3Faded` → Repair **недоступен** (Gen 3 нельзя ремонтировать).
3. Вставить `CFTestBlueprintInfinite` → Repair **недоступен** (бесконечные uses).

### 3.5 Copy: базовое копирование

**Входные данные:**
- Стол: `CFTestBlueprintTable`
- Чертёж: `CFTestBlueprintGen0Full` (Gen 0, 12/12 uses)
- Инструменты: `Pen`
- Расходники: `Paper` (1)

**Проверки:**
1. Вставить чертёж Gen 0 → в Information: `Gen 0`, `Uses: 12/12`.
2. Вставить `Pen` и `Paper` в Storage.
3. Выбрать операцию **Copy** → кнопка Execute активна.
4. Нажать Execute, дождаться DoAfter.
5. Проверить оригинал: uses уменьшились на 1 (`11/12`).
6. Проверить: появился новый чертёж (в руках или на полу):
   - Generation: 1 (увеличился на 1)
   - MaxUses: 6 (половина от оригинала)
   - UsesRemaining: 6 (полный)
7. Проверить: `Paper` потреблена, `Pen` остался.

### 3.6 Copy: копирование копии (Generation cascade)

**Входные данные:**
- Стол: `CFTestBlueprintTable`
- Чертёж: `CFTestBlueprintGen1Full` (Gen 1, 6/6 uses)
- Инструменты: `Pen`
- Расходники: `Paper` (2)

**Проверки:**
1. Скопировать Gen 1 чертёж.
2. Проверить новый чертёж:
   - Generation: 2
   - MaxUses: 3 (половина от 6)
3. Скопировать Gen 2 чертёж.
4. Проверить новый чертёж:
   - Generation: 3
   - MaxUses: 1 (минимум для Gen 3)

### 3.7 Copy: проверка ограничений

**Входные данные:**
- Стол: `CFTestBlueprintTable`
- Чертежи: `CFTestBlueprintGen0Faded` (0 uses), `CFTestBlueprintGen3` (Gen 3), `CFTestBlueprintInfinite`

**Проверки:**
1. Вставить выцветший чертёж → Copy **недоступен** (uses = 0).
2. Вставить Gen 3 чертёж → Copy **недоступен** (максимальное поколение).
3. Вставить бесконечный чертёж → Copy **недоступен**.

### 3.8 Study: базовое изучение

**Входные данные:**
- Стол: `CFTestBlueprintTableGuaranteed` (100% шанс)
- Источник: `CFTestStudySourceBasic`
- Инструменты: `Pen`, `Multitool`
- Расходники: `Paper` (2)

**Проверки:**
1. Вставить `CFTestStudySourceBasic` в Main Slot → в Information: `Study Chance: 100%`.
2. Вставить `Pen`, `Multitool`, `Paper` (2) в Storage.
3. Выбрать операцию **Study** → кнопка Execute активна.
4. Нажать Execute, дождаться DoAfter.
5. Проверить: появился новый чертёж (`CFTestBlueprintStackSteel`):
   - Generation: 1 (изученный чертёж всегда Gen 1)
   - UsesRemaining: MaxUses (полный)
6. Проверить: источник изучения остался в Main Slot.
7. Проверить: `Paper` (2) потреблены, инструменты остались.

### 3.9 Study: случайный выбор из нескольких чертежей

**Входные данные:**
- Стол: `CFTestBlueprintTableGuaranteed`
- Источник: `CFTestStudySourceMultiple`
- Необходимые инструменты и расходники

**Проверки:**
1. Выполнить Study несколько раз.
2. Убедиться, что получаются разные чертежи (один из: `CFTestBlueprintStackSteel`, `CFTestBlueprintToolWelder`, `CFTestBlueprintMultiStack`).

### 3.10 Study: провал изучения

**Входные данные:**
- Стол: `CFTestBlueprintTableNoStudy` (0% шанс)
- Источник: `CFTestStudySourceBasic`
- Необходимые инструменты и расходники

**Проверки:**
1. Вставить источник → в Information: `Study Chance: 0%`.
2. Выполнить Study.
3. Проверить: появляется попап "Failed to study the item".
4. Проверить: новый чертёж **не** появился.
5. Проверить: расходники **потреблены** (даже при провале).

### 3.11 Study: негативный тест - предмет без CFBlueprintStudySourceComponent

**Входные данные:**
- Стол: `CFTestBlueprintTable`
- Предмет: `CFTestItemNoStudy` (обычный предмет)

**Проверки:**
1. Вставить `CFTestItemNoStudy` в Main Slot.
2. Убедиться, что слот показывает предмет, но операция **Study** недоступна.
3. Попытаться нажать Study → ничего не происходит или показывается ошибка.

### 3.12 Study: негативный тест - чертёж вместо источника

**Входные данные:**
- Стол: `CFTestBlueprintTable`
- Чертёж: любой чертёж (например `CFTestBlueprintGen0Full`)

**Проверки:**
1. Вставить чертёж в Main Slot.
2. Убедиться, что UI показывает информацию о чертеже (Recipe, Generation, Uses).
3. Убедиться, что операция **Study** недоступна для чертежей.

---

## 4) Тесты требований операций (Requirements)

### 4.1 Недостающие инструменты

**Входные данные:**
- Стол: `CFTestBlueprintTable`
- Чертёж: `CFTestBlueprintGen0Partial`
- Storage: пусто (нет Pen)

**Проверки:**
1. Вставить чертёж → Restore недоступен.
2. Требования показывают `0/1` для Pen.
3. Добавить `Pen` → Restore становится доступен.

### 4.2 Недостающие расходники

**Входные данные:**
- Стол: `CFTestBlueprintTable`
- Чертёж: `CFTestBlueprintGen0Full`
- Инструменты: `Pen`
- Storage: нет `Paper`

**Проверки:**
1. Вставить чертёж и Pen → Copy недоступен.
2. Требования показывают `0/1` для Paper.
3. Добавить `Paper` → Copy становится доступен.

### 4.3 Проверка нерасходуемости инструментов

**Входные данные:**
- Стол: `CFTestBlueprintTable`
- Чертёж: `CFTestBlueprintGen0Partial`
- Инструменты: 1x `Pen`

**Проверки:**
1. Выполнить Restore 5 раз подряд.
2. Убедиться, что `Pen` остался в Storage после всех операций.

### 4.4 Проверка расхода расходников

**Входные данные:**
- Стол: `CFTestBlueprintTable`
- Чертёж: `CFTestBlueprintGen0Full`
- Инструменты: `Pen`
- Расходники: 3x `Paper`

**Проверки:**
1. Выполнить Copy → осталось 2 `Paper`.
2. Выполнить Copy → осталось 1 `Paper`.
3. Выполнить Copy → осталось 0 `Paper`.
4. Попытаться Copy → недоступен (нет Paper).

---

## 5) Тесты Generation и MaxUses

### 5.1 Уменьшение MaxUses при копировании

| Исходный Gen | Исходный MaxUses | Копия Gen | Копия MaxUses |
|--------------|------------------|-----------|---------------|
| 0            | 12               | 1         | 6             |
| 1            | 6                | 2         | 3             |
| 2            | 3                | 3         | 1             |
| 2            | 4                | 3         | 1             |
| 0            | 8                | 1         | 4             |
| 1            | 4                | 2         | 2             |

**Проверки:**
1. Для каждой строки таблицы создать чертёж с указанным Gen и MaxUses.
2. Скопировать и проверить результирующие Gen и MaxUses.

### 5.2 Generation 3 - предел копирования

**Входные данные:**
- Стол: `CFTestBlueprintTable`
- Чертёж: `CFTestBlueprintGen3`

**Проверки:**
1. Вставить Gen 3 чертёж.
2. Убедиться, что **все** операции (Restore, Copy, Repair) недоступны.
3. Чертёж можно только использовать для крафта на верстаке.

---

## 6) Тесты UI Blueprint Table

### 6.1 Отображение информации о чертеже

**Проверки:**
1. Вставить чертёж → проверить отображение:
   - Recipe: ID рецепта
   - Generation: Gen X
   - Uses: X/Y
   - Status: Faded (если 0 uses)

### 6.2 Отображение информации об источнике изучения

**Проверки:**
1. Вставить источник изучения → проверить отображение:
   - Study Chance: X%

### 6.3 Отображение требований операции

**Проверки:**
1. Выбрать разные операции.
2. Убедиться, что для каждой операции показываются правильные требования:
   - Restore: Pen (tool)
   - Copy: Paper (1), Pen (tool)
   - Study: Paper (2), Multitool (tool), Pen (tool)
   - Repair: Paper (1), SheetPlastic1 (1), Pen (tool)

### 6.4 Кнопки Insert/Remove

**Проверки:**
1. Взять предмет в руку → Insert работает.
2. Нажать Remove на предмете в Main Slot → предмет в руке или на полу.
3. Нажать Remove на предмете в Storage → предмет в руке или на полу.
4. Без предмета в руке → Insert показывает попап "You are not holding an item".

### 6.5 Переключение операций

**Проверки:**
1. Кликнуть на разные кнопки операций (Restore, Copy, Study, Repair).
2. Убедиться, что выбранная операция подсвечивается.
3. Убедиться, что требования обновляются для выбранной операции.

---

## 7) Интеграционные тесты

### 7.1 Полный цикл: Study → Use → Restore → Copy

1. Заспавнить `CFTestBlueprintTableGuaranteed` и `CFTestStudySourceBasic`.
2. Выполнить Study → получить чертёж Gen 1.
3. Использовать чертёж для крафта на верстаке несколько раз.
4. Восстановить uses с помощью Restore.
5. Скопировать чертёж → получить Gen 2.
6. Повторить цикл до Gen 3.

### 7.2 Полный цикл: Use → Repair → Restore

1. Использовать чертёж до 0 uses (Faded).
2. Выполнить Repair → получить 1 use.
3. Выполнить Restore несколько раз → восстановить до максимума.

### 7.3 Проверка DoAfter отмены

1. Начать любую операцию (Execute).
2. Во время DoAfter сделать шаг или получить урон.
3. Убедиться, что операция отменилась.
4. Убедиться, что расходники **не** потреблены при отмене.

---

## 8) Examine чертежей

### 8.1 Examine нового чертежа

**Проверки:**
1. Заспавнить `CFTestBlueprintGen0Full`.
2. Examine в деталях.
3. Проверить отображение:
   - Generation: Gen 0
   - Uses: 12/12
   - Статус "Faded" отсутствует

### 8.2 Examine выцветшего чертежа

**Проверки:**
1. Заспавнить `CFTestBlueprintGen0Faded`.
2. Examine в деталях.
3. Проверить отображение:
   - Generation: Gen 0
   - Uses: 0/12
   - Статус: **Faded**

### 8.3 Examine чертежа высокого поколения

**Проверки:**
1. Заспавнить `CFTestBlueprintGen3`.
2. Examine в деталях.
3. Проверить отображение:
   - Generation: **Gen 3**
   - Uses: 1/1

---

## 9) Краткая таблица доступности операций

| Состояние чертежа        | Restore | Copy | Repair |
|--------------------------|---------|------|--------|
| Gen 0-2, полный          | ❌      | ✅   | ❌     |
| Gen 0-2, частичный       | ✅      | ✅   | ❌     |
| Gen 0-2, выцветший (0)   | ❌      | ❌   | ✅     |
| Gen 3, любой uses > 0    | ❌      | ❌   | ❌     |
| Gen 3, выцветший         | ❌      | ❌   | ❌     |
| InfiniteUses             | ❌      | ❌   | ❌     |

| Состояние источника      | Study   |
|--------------------------|---------|
| С CFBlueprintStudySource | ✅      |
| Без компонента           | ❌      |

---

## 10) Чеклист для ручного тестирования

- [ ] Restore увеличивает uses на 1
- [ ] Restore недоступен при полных uses
- [ ] Restore недоступен при 0 uses
- [ ] Restore недоступен для Gen 3
- [ ] Restore недоступен для InfiniteUses
- [ ] Repair даёт 1 use выцветшему чертежу
- [ ] Repair недоступен при uses > 0
- [ ] Repair недоступен для Gen 3
- [ ] Repair недоступен для InfiniteUses
- [ ] Copy уменьшает uses оригинала на 1
- [ ] Copy создаёт чертёж с Gen + 1
- [ ] Copy создаёт чертёж с MaxUses / 2 (минимум 1)
- [ ] Copy недоступен при 0 uses
- [ ] Copy недоступен для Gen 3
- [ ] Copy недоступен для InfiniteUses
- [ ] Study работает с CFBlueprintStudySourceComponent
- [ ] Study создаёт чертёж Gen 1
- [ ] Study может провалиться (зависит от studyBaseChance)
- [ ] Study недоступен для обычных предметов
- [ ] Study недоступен для чертежей
- [ ] Инструменты не расходуются
- [ ] Расходники потребляются
- [ ] DoAfter отмена не потребляет ресурсы
- [ ] UI корректно отображает информацию
- [ ] Examine показывает Generation и Uses
