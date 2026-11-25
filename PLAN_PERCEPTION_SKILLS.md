# План: Perception-based Skills для Forge SPECIAL

## Статус: 🔧 К РЕАЛИЗАЦИИ

---

## Анализ RMCSkill для Perception

### Релевантные навыки

| Skill | Механика | Применимость |
|-------|----------|--------------|
| **ExamineRequiresSkill** | Гейтинг информации | ✅ Очень сильная |
| **ReagentExamination** | Видимость реагентов | ✅ Очень сильная |
| **ProximityDetection** | Радиус обнаружения | ✅ Сильная |

### Разделение событий (без пересечений)

| Система | События | Статус |
|---------|---------|--------|
| **CFStrengthModifierSystem** | GetMeleeDamageEvent, GetThrownDamageEvent, GetEmbedRemovalTimeEvent, GetPryTimeModifierEvent | ✅ Strength |
| **CFPerceptionModifierSystem** | GetEyePvsScaleEvent, CFZoomResetEvent | ✅ Vision |
| **CFExaminePerceptionSystem** (NEW) | ExaminedEvent | 🔧 Examine |
| **CFPerceptionDetectionSystem** (NEW) | ProximityDetectionAttemptEvent | 🔧 Detection |

**Вывод:** Никакого смешивания - каждая система использует свои события.

---

## Этап 1: Examine Gating

### Что видит игрок:
> Игрок с низким Perception (1-4) осматривает таблетку:
> "Это какая-то таблетка. Вы не можете определить её содержимое."
>
> Игрок с высоким Perception (5+) осматривает ту же таблетку:
> "Таблетка бикаридина. Содержит: Бикаридин (15u)"

### Существующий пример (RMC):
```yaml
# Resources/Prototypes/_RMC14/Entities/Objects/Medical/pills.yml
- type: ExamineRequiresSkill
  unskilledExamine: cm-pill-contents-unknown
  skilledExamine: cm-pill-contents-bicaridine
  skills:
    RMCSkillMedical: 1
```

### Forge компонент:
```csharp
[RegisterComponent, NetworkedComponent]
public sealed partial class CFExaminePerceptionComponent : Component
{
    [DataField] public int MinPerception = 5;
    [DataField] public LocId? LowPerceptionText;
    [DataField] public LocId HighPerceptionText;
    [DataField] public int ExaminePriority = 1000;
}
```

---

## Этап 2: Reagent Visibility

### Что видит игрок:
> Игрок с низким Perception осматривает бутылку:
> "Бутылка с какой-то жидкостью."
>
> Игрок с высоким Perception:
> "Бутылка содержит: Вода (50u), Этанол (20u)"

### Существующий пример (RMC):
```yaml
# Resources/Prototypes/_RMC14/Entities/Clothing/Pouches/rmc_reagent_canister.yml
- type: ReagentExaminationRequiresSkill
  containerId: pressurized_reagent_canister
  unskilledExamine: rmc-reagent-pouch-unskilled
  skilledExamineContains: rmc-reagent-pouch-examine-contains
  skills:
    RMCSkillMedical: 1
```

### Forge компонент:
```csharp
[RegisterComponent, NetworkedComponent]
public sealed partial class CFReagentExaminePerceptionComponent : Component
{
    [DataField] public int MinPerception = 6;
    [DataField] public LocId? LowPerceptionText;
    [DataField] public LocId ContainsText;
    [DataField] public LocId EmptyText;
    [DataField] public string ContainerId = "beaker";
}
```

---

## Этап 3: Detection Range

### Что видит игрок:
> Игрок с низким Perception (1) использует детектор аномалий:
> - Радиус обнаружения: 17 тайлов (84% от базовых 20)
> - Аномалия на расстоянии 18 тайлов НЕ обнаружена
>
> Игрок с высоким Perception (10):
> - Радиус обнаружения: 24 тайла (120% от базовых 20)
> - Аномалия на расстоянии 18 тайлов ОБНАРУЖЕНА

### Существующий пример (vanilla):
```yaml
# Resources/Prototypes/Entities/Objects/Specific/Research/anomaly.yml
- type: ProximityDetector
  range: 20
  components:
    - type: Anomaly
```

### Forge система:
- Подписка на `ProximityDetectionAttemptEvent`
- Модификация `range` на основе Perception
- Формула: `range * (0.8 + 0.04 * Perception)`

---

## Файлы для создания

| Файл | Тип |
|------|-----|
| `_Forge/Special/Examine/CFExaminePerceptionComponent.cs` | Component |
| `_Forge/Special/Examine/CFReagentExaminePerceptionComponent.cs` | Component |
| `_Forge/Special/Examine/CFExaminePerceptionSystem.cs` | System |
| `_Forge/Special/Detection/CFPerceptionDetectionSystem.cs` | System |
| `Resources/Locale/en-US/_Forge/perception-examine.ftl` | Locale |

---

## Копируем паттерн из RMC

| RMC Файл | Forge Аналог |
|----------|--------------|
| `ExamineRequiresSkillComponent.cs` | `CFExaminePerceptionComponent.cs` |
| `ReagentExaminationRequiresSkillComponent.cs` | `CFReagentExaminePerceptionComponent.cs` |
| `SkillsSystem.OnExamineRequiresSkill()` | `CFExaminePerceptionSystem.OnExamined()` |

---

## Тестовые прототипы

**Файл:** `Resources/Prototypes/_Forge/Test/perception_test.yml`

```yaml
# Тест Examine Gating
- type: entity
  id: CFTestPerceptionPill
  parent: BaseItem
  name: mysterious pill
  description: A pill with unknown contents.
  components:
  - type: Sprite
    sprite: Objects/Specific/Medical/pills.rsi
    state: pill
  - type: CFExaminePerception
    minPerception: 5
    lowPerceptionText: cf-perception-pill-unknown
    highPerceptionText: cf-perception-pill-known

# Тест Reagent Visibility
- type: entity
  id: CFTestPerceptionBottle
  parent: BaseItem
  name: mysterious bottle
  description: A bottle with some liquid.
  components:
  - type: Sprite
    sprite: Objects/Specific/Chemistry/bottle.rsi
    state: bottle
  - type: SolutionContainerManager
    solutions:
      drink:
        maxVol: 50
        reagents:
        - ReagentId: Water
          Quantity: 30
  - type: CFReagentExaminePerception
    minPerception: 6
    containerId: drink
    lowPerceptionText: cf-perception-reagent-unknown
    containsText: cf-perception-reagent-contains
    emptyText: cf-perception-reagent-empty

# Тест Detection Range (если используем ProximityDetector)
- type: entity
  id: CFTestPerceptionDetector
  parent: BaseItem
  name: perception detector
  description: Detects nearby entities. Range depends on your Perception.
  components:
  - type: Sprite
    sprite: Objects/Devices/locator.rsi
    state: locator
  - type: ProximityDetector
    range: 15
    components:
    - type: MobState
  - type: ProximityBeeper
  - type: Beeper
    minBeepInterval: 0.2
    maxBeepInterval: 1.0
```

**Файл:** `Resources/Locale/en-US/_Forge/perception-examine.ftl`

```ftl
# Examine Gating
cf-perception-pill-unknown = You can't determine the contents of this pill.
cf-perception-pill-known = This is a healing pill containing medicine.

# Reagent Visibility
cf-perception-reagent-unknown = You can't identify what's inside.
cf-perception-reagent-contains = Contains: {$reagents}
cf-perception-reagent-empty = The container is empty.
```
