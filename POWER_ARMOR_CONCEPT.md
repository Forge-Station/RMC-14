# Power Armor - Game Design Concept Document

**Версия**: 1.1
**Дата**: 2026-01-18
**Статус**: В разработке

---

## Обзор

Power Armor (Силовая Броня) — это управляемый экзоскелет на батарейном питании. В отличие от обычной брони, это **отдельная механическая сущность**, в которую игрок буквально "переносит своё сознание".

### Основная концепция

```
┌─────────────────────────────────────────────────────────────┐
│                    АРХИТЕКТУРА MIND TRANSFER                 │
├─────────────────────────────────────────────────────────────┤
│  Игрок входит в броню:                                      │
│  1. Тело игрока → контейнер внутри брони (скрыто)          │
│  2. Сознание игрока → переносится в броню                  │
│  3. Игрок теперь ЯВЛЯЕТСЯ бронёй                           │
│                                                              │
│  Игрок выходит из брони:                                    │
│  1. Сознание → возвращается в тело                         │
│  2. Тело → извлекается из контейнера                       │
│  3. Броня остаётся пустой оболочкой                        │
└─────────────────────────────────────────────────────────────┘
```

---

## Основные характеристики

### Физические параметры

| Параметр | Значение | Описание |
|----------|----------|----------|
| HP | 500 | Прочность брони |
| Масса | ~500 кг | density: 1000, radius: 0.40 |
| Базовая скорость | 2.5 (walk) / 4.0 (sprint) | Фиксированная, не зависит от пилота |
| Урон рукопашной | 35 Blunt | Механические кулаки |
| Тип урона | Inorganic | Не получает биологический урон |

### Энергосистема

| Параметр | Значение по умолчанию | Описание |
|----------|----------------------|----------|
| Idle Drain | 1.0/сек | Расход на холостом ходу |
| Movement Drain | 0.5/тайл | Расход при движении |
| Speed Degrade Threshold | 25% | Порог замедления |
| Empty Speed Multiplier | 0.0 | Скорость при разряде (остановка) |

**Поведение при разряде батареи:**
- **>25%** энергии → полная скорость
- **<25%** энергии → линейное замедление
- **0%** энергии → полная остановка

---

## Взаимодействие с бронёй

### Вход в броню

**Требования:**
1. Броня открыта (`IsOpen = true`)
2. Броня пуста (нет пилота)
3. Броня не сломана
4. Пилот проходит whitelist (если настроен)
5. Руки пилота свободны
6. Слоты `back`, `belt`, `outerClothing`, `head` пусты

**Процесс:**
```
Взаимодействие рукой → DoAfter (3 сек) → Mind Transfer → Управление бронёй
```

### Выход из брони

**Изнутри (пилот):**
1. Открыть люк (action)
2. Нажать Exit (action)
3. DoAfter (2 сек)
4. Mind Transfer обратно в тело

**Снаружи (другой игрок):**
1. Force Open (8 сек DoAfter)
2. Extract Pilot (5 сек DoAfter)

### Тайминги взаимодействий

| Действие | Время | Описание |
|----------|-------|----------|
| Open (пустая) | 3 сек | Открыть люк снаружи |
| Force Open (с пилотом) | 8 сек | Принудительно открыть |
| Entry | 3 сек | Войти в броню |
| Exit | 2 сек | Выйти из брони |
| Extract Pilot | 5 сек | Извлечь пилота снаружи |
| Battery Remove (key) | 3 сек | Извлечь батарею ключом |
| Battery Remove (crowbar) | 20 сек | Извлечь батарею ломом |

---

## Инвентарь и слоты

### Слоты брони

Броня имеет собственную систему инвентаря (не от пилота):
- **2 руки** (Left Hand, Right Hand)
- **back** — интегрированное хранилище (CFPowerArmorBackpack)
- **Модули** — до 3 штук

### Интегрированный рюкзак

```yaml
CFPowerArmorBackpack:
  - SelfUnremovableClothing  # Пилот не может снять
  - Пустой equipped sprite   # Не рендерится на модели
  - Наследует от CMBackpackMarine
```

### Контейнеры

| Контейнер | Тип | Назначение |
|-----------|-----|------------|
| `cf-power-armor-pilot` | ContainerSlot | Тело пилота |
| `cf-power-armor-battery` | ContainerSlot | Батарея |
| `cf-power-armor-modules` | Container | Модули (до 3) |

---

## Интеграция с S.P.E.C.I.A.L.

Power Armor взаимодействует с системой статов пилота особым образом — броня является **отдельной сущностью**, но использует **некоторые** навыки пилота.

### Какие статы наследуются

| Стат | Наследуется? | Как работает | Причина |
|------|--------------|--------------|---------|
| **Strength** | ✅ ДА | Влияет на урон | Пилот управляет сервоприводами |
| **Perception** | ✅ ДА | Zoom, PVS, точность | Пилот видит через визор |
| **Endurance** | ❌ НЕТ | — | У брони свой HP (500) |
| **Charisma** | ✅ ДА | Социальные проверки | Пилот говорит через броню |
| **Intelligence** | ✅ ДА | Множитель XP | Пилот учится |
| **Agility** | ❌ НЕТ | — | Скорость брони фиксирована |
| **Luck** | ✅ ДА | Разные проверки | Мета-стат, работает везде |

### Evasion (Уклонение)

**НЕ РАБОТАЕТ** на броне. Power Armor — тяжёлая машина, она не уклоняется от атак.

### Техническая реализация

```csharp
// CFSharedSpecialSystem.GetStat()
public int GetStat(EntityUid entity, CFSpecialStatType stat)
{
    // Power Armor inherits stats from stored pilot body
    if (TryComp<CFPowerArmorComponent>(entity, out var armor) &&
        armor.StoredPilotBody is { } pilotBody &&
        TryComp<CFSpecialComponent>(pilotBody, out var pilotSpecial))
    {
        return pilotSpecial.Stats.GetValueOrDefault(stat, DefaultValue);
    }
    // ... normal path
}
```

### Меню SPECIAL в броне

Пилот может открыть меню SPECIAL находясь в броне:
- Action выдаётся броне при входе пилота
- UI открывается на теле пилота (в контейнере)
- Изменения сохраняются на теле пилота
- При выходе все изменения остаются

---

## Опыт и убийства

### XP Redirect

Когда Power Armor убивает врага:
1. Система определяет, что killer = Power Armor
2. Проверяет `StoredPilotBody`
3. **Перенаправляет XP и убийства на тело пилота**

```csharp
// CFExperienceSystem.OnMobStateChanged()
var xpRecipient = killer;
if (TryComp<CFPowerArmorComponent>(killer, out var armor) &&
    armor.StoredPilotBody is { } pilotBody)
{
    xpRecipient = pilotBody;  // XP goes to pilot
}
```

### Множитель Intelligence

Intelligence пилота применяется к XP:
- INT 1 → ×0.5 XP
- INT 5 → ×1.0 XP
- INT 10 → ×1.5 XP

---

## Батарея и энергия

### Совместимые батареи

По умолчанию — стандартные PowerCell. Можно настроить whitelist.

### Установка батареи

```
Взять батарею → Использовать на броне → Батарея вставлена
```

### Извлечение батареи

| Инструмент | Время | Требование |
|------------|-------|------------|
| PA Key Tool | 3 сек | Специальный ключ |
| Crowbar (Prying) | 20 сек | Любой лом |

### Энергия и скорость

```
Energy > 25%  → Full Speed (1.0×)
Energy < 25%  → Linear degradation
Energy = 0%   → No movement (0.0×)
```

---

## Модули

### Система модулей

- Максимум: **3 модуля** на броню
- Whitelist настраивается per-armor
- Каждый модуль имеет свой `InstallDelay`

### Установка модуля

```
Взять модуль → Использовать на броне → DoAfter → Модуль установлен
```

### Удаление модуля

Через UI Power Armor (action Inventory).

---

## Состояния брони

### Visual States

| Состояние | Спрайт |
|-----------|--------|
| Closed | `patest-closed` |
| Open | `patest-open` |
| Closed + Helmet Off | `patest-closed-helmetoff` |
| Open + Helmet Off | `patest-open-helmetoff` |
| Broken | `patest-destroyed` |
| Light On | `patest-lighton` (overlay) |

### Broken State

При достижении 0 HP:
1. `IsBroken = true`
2. Пилот принудительно извлекается
3. Все предметы выпадают из рук
4. Броня больше нефункциональна

---

## Actions (Действия пилота)

Когда игрок управляет бронёй, ему доступны action'ы:

| Action | Описание |
|--------|----------|
| Toggle Hatch | Открыть/закрыть люк |
| Exit | Покинуть броню |
| Inventory | Открыть UI модулей/батареи |
| SPECIAL Menu | Меню статов (если пилот имеет CFSpecialComponent) |

---

## Физика и перетаскивание

### Pullable

Power Armor можно перетаскивать (Q + ЛКМ):
- Масса ~500 кг
- Система pull замедляется при массе >70 кг
- Практически невозможно сдвинуть без помощи

### Physics

```yaml
- type: Physics
  bodyType: KinematicController  # Как у мобов
- type: Fixtures
  fixtures:
    fix1:
      density: 1000
      radius: 0.40
      mask: [MobMask]
      layer: [MobLayer]
```

---

## Взлом дверей и ящиков (Prying)

Power Armor может **вскрывать двери и ящики голыми руками**, подобно Xeno. Это реализовано через компонент `PryingComponent`.

### Компонент Prying

```yaml
- type: Prying
  pryPowered: true    # Может вскрывать запитанные двери
  speedModifier: 1.5  # Быстрее обычного (×1.5 скорость)
```

### Что можно вскрывать

| Цель | Управление | Система | Требования |
|------|------------|---------|------------|
| **Двери** | Alt+ЛКМ | `PryingSystem` | `PryingComponent` на броне |
| **Ящики CFSpecialLock** | ЛКМ (пустая рука) | `CFSpecialLockSystem` | `PryingComponent` + Strength |

### Механика для ящиков CFSpecialLock

1. Игрок кликает пустой рукой по заблокированному ящику
2. Система проверяет `PryingComponent` на броне
3. Проверяется **Strength пилота** (наследуется через `GetStat()`)
4. Если STR >= RequiredStrength → начинается DoAfter
5. Время вскрытия модифицируется `speedModifier` из PryingComponent
6. Замок **ломается** навсегда (как при использовании лома)

### Техническая реализация

```csharp
// CFSpecialLockSystem.cs - bare-hands prying
private void OnInteractHand(Entity<CFSpecialLockComponent> ent, ref InteractHandEvent args)
{
    // Только для сущностей с PryingComponent (Power Armor, Xenos)
    if (!TryComp<PryingComponent>(args.User, out var prying))
        return;

    if (!prying.Enabled)
        return;

    args.Handled = true;
    TryStartBareHandPry(ent, args.User, prying);
}
```

### Почему две разные системы?

| Система | Проверяет | Цели |
|---------|-----------|------|
| `PryingSystem` | `PryingComponent` на user | Двери (`DoorComponent`) |
| `CFSpecialLockSystem` | Tool quality "Prying" **ИЛИ** `PryingComponent` | Ящики (`CFSpecialLockComponent`) |

Изначально `CFSpecialLockSystem` проверяла только tool quality (требовался лом). Добавлен handler `InteractHandEvent` для поддержки bare-hands prying.

---

## Звуки

| Событие | Звук |
|---------|------|
| Open | `/Audio/Machines/airlock_open.ogg` |
| Close | `/Audio/Machines/airlock_close.ogg` |
| Entry | `/Audio/Mecha/sound_mecha_hydraulic.ogg` |
| Exit | `/Audio/Mecha/sound_mecha_hydraulic.ogg` |
| Low Power | `/Audio/Machines/machine_switch.ogg` |
| Footsteps | `/Audio/Mecha/sound_mecha_powerloader_step.ogg` |
| Destroyed | `collection: MetalBreak` |
| Melee Hit | `collection: MetalThud` |

---

## Теги

```yaml
tags:
  - DoorBumpOpener  # Автоматически открывает двери при столкновении
  - FootstepSound   # Играет звуки шагов
```

---

## Файлы реализации

### Code

| Файл | Описание |
|------|----------|
| `Content.Shared/_Forge/PowerArmor/CFPowerArmorComponent.cs` | Основной компонент |
| `Content.Shared/_Forge/PowerArmor/SharedCFPowerArmorSystem.cs` | Shared логика |
| `Content.Server/_Forge/PowerArmor/CFPowerArmorSystem.cs` | Server логика (mind transfer) |
| `Content.Server/_Forge/PowerArmor/CFPowerArmorDestroyedBehavior.cs` | Поведение при уничтожении |
| `Content.Shared/_Forge/Storage/CFSpecialLockSystem.cs` | Bare-hands prying для ящиков |

### Prototypes

| Файл | Описание |
|------|----------|
| `Resources/Prototypes/_Forge/Entities/Objects/PowerArmor/cf_power_armor.yml` | Основной прототип |
| `Resources/Prototypes/_Forge/Entities/Objects/PowerArmor/cf_power_armor_backpack.yml` | Интегрированный рюкзак |
| `Resources/Prototypes/_Forge/Entities/Objects/PowerArmor/cf_power_armor_inventory.yml` | Шаблон инвентаря |
| `Resources/Prototypes/_Forge/Actions/cf_power_armor_actions.yml` | Actions |
| `Resources/Prototypes/_Forge/Entities/Objects/Tools/cf_power_armor_key.yml` | Ключ PA |

---

## Планируемые улучшения

### Выполнено (v1.2)

- [x] Bare-hands prying (двери и ящики CFSpecialLock)
- [x] Pullable (перетаскивание)
- [x] SPECIAL меню из брони
- [x] Perception zoom/PVS в реальном времени
- [x] Flashlight toggle action
- [x] Energy drain для фонарика (+0.5/сек)
- [x] Energy drain при prying (5 единиц за взлом)

---

## Future Module Actions (TODO)

Потенциальные Actions для реализации как модули улучшения Power Armor.

### Категория 1: Визорные режимы (Helmet Visor)

#### Night Vision
- **ID**: `CFActionPowerArmorNightVision`
- **Module**: `CFPowerArmorModuleNightVision`
- **Description**: Переключает режим ночного видения. Экран становится зеленоватым, тёмные области видны.
- **Energy Cost**: 0.3/сек (while active)
- **Cooldown**: Toggle (on/off)
- **Implementation**: Medium
- **Notes**: Использовать существующую систему NightVision из RMC14. Нужен shader overlay.
- **Reference Files**:
  - `Content.Shared/_RMC14/NightVision/` — система ночного видения
  - `Content.Client/_RMC14/NightVision/NightVisionOverlay.cs` — shader overlay
  - `Resources/Prototypes/_RMC14/Entities/Clothing/Eyes/glasses.yml` — пример NightVisionComponent

#### Thermal Vision
- **ID**: `CFActionPowerArmorThermalVision`
- **Module**: `CFPowerArmorModuleThermalVision`
- **Description**: Тепловизор — видит живых существ сквозь стены (ограниченный радиус).
- **Energy Cost**: 0.5/сек (while active)
- **Cooldown**: Toggle (on/off)
- **Implementation**: Hard
- **Notes**: Требует интеграцию с системой X-ray vision. Возможно OP — нужен баланс.
- **Reference Files**:
  - `Content.Shared/Eye/Blinding/Components/TemporaryBlindnessComponent.cs` — пример vision modifiers
  - `Content.Shared/_RMC14/Xenonids/Watch/` — Xeno Watch (spectate system)
  - `Content.Client/_RMC14/NightVision/` — overlay система

#### Zoom (Optics)
- **ID**: `CFActionPowerArmorZoom`
- **Module**: `CFPowerArmorModuleOptics`
- **Description**: Увеличение обзора (как снайперский прицел). Расширяет PVS.
- **Energy Cost**: 0.2/сек (while active)
- **Cooldown**: Toggle (on/off)
- **Implementation**: Easy
- **Notes**: Уже есть похожая логика в Perception zoom. Можно сделать независимым модулем.
- **Reference Files**:
  - `Content.Shared/_RMC14/Scoping/` — система прицеливания с zoom
  - `Content.Shared/_RMC14/Xenonids/Zoom/` — Xeno Zoom action
  - `Content.Shared/_Forge/Special/Perception/` — Perception-based zoom
  - `Resources/Prototypes/_RMC14/Actions/xeno_self_actions.yml` — ActionXenoZoom

#### Motion Detector
- **ID**: `CFActionPowerArmorMotionDetector`
- **Module**: `CFPowerArmorModuleMotionDetector`
- **Description**: Периодический пинг, показывающий движущиеся объекты в радиусе.
- **Energy Cost**: 2.0 за пинг
- **Cooldown**: 5 секунд
- **Implementation**: Medium
- **Notes**: Использовать RMC14 Smartgun motion detector как референс. Показывает blips на HUD.
- **Reference Files**:
  - `Content.Shared/_RMC14/Weapons/Ranged/MotionDetector/` — Motion Detector система
  - `Content.Client/_RMC14/Weapons/Ranged/MotionDetector/` — UI blips
  - `Resources/Prototypes/_RMC14/Actions/marine_smartgun_actions.yml` — RMCActionToggleMotionDetector

#### Med-HUD
- **ID**: `CFActionPowerArmorMedHUD`
- **Module**: `CFPowerArmorModuleMedHUD`
- **Description**: Показывает здоровье союзников над головами.
- **Energy Cost**: 0.1/сек (while active)
- **Cooldown**: Toggle (on/off)
- **Implementation**: Easy
- **Notes**: Стандартный ShowHealthBars. Можно комбинировать с другими HUD.
- **Reference Files**:
  - `Content.Shared/_RMC14/Medical/HUD/` — RMC Medical HUD
  - `Content.Shared/Inventory/InventorySystem.Equip.cs` — ShowHealthBars relay
  - `Resources/Prototypes/_RMC14/Actions/marine_action_items.yml` — RMCActionToggleMedhud

#### Sec-HUD
- **ID**: `CFActionPowerArmorSecHUD`
- **Module**: `CFPowerArmorModuleSecHUD`
- **Description**: Показывает криминальный статус и wanted level.
- **Energy Cost**: 0.1/сек (while active)
- **Cooldown**: Toggle (on/off)
- **Implementation**: Easy
- **Notes**: Использовать существующий SecurityHUD.
- **Reference Files**:
  - `Content.Client/Overlays/ShowSecurityIconsSystem.cs` — Security HUD overlay
  - `Resources/Prototypes/_RMC14/Actions/marine_action_items.yml` — RMCActionToggleSechud

---

### Категория 2: Боевые способности (Combat)

#### Dash
- **ID**: `CFActionPowerArmorDash`
- **Module**: `CFPowerArmorModuleServoDash`
- **Description**: Короткий рывок вперёд (3-4 тайла). Пробивает сквозь мобов.
- **Energy Cost**: 15 единиц
- **Cooldown**: 8 секунд
- **Implementation**: Medium
- **Notes**: Использовать Xeno Dash/Ninja Dash как референс. WorldTargetAction для направления.
- **Reference Files**:
  - `Content.Shared/_RMC14/Xenonids/Leap/` — Xeno Leap/Dash система
  - `Content.Shared/Ninja/Systems/EnergyKatanaSystem.cs` — Ninja Dash
  - `Resources/Prototypes/_RMC14/Actions/xeno_offense_actions.yml` — ActionXenoDash, ActionXenoLeap
  - `Resources/Prototypes/Actions/ninja.yml` — ActionEnergyKatanaDash

#### Fortify
- **ID**: `CFActionPowerArmorFortify`
- **Module**: `CFPowerArmorModuleDefenseMatrix`
- **Description**: Режим укрепления — +50% защиты, но нельзя двигаться.
- **Energy Cost**: 1.0/сек (while active)
- **Cooldown**: Toggle (3 сек delay между переключениями)
- **Implementation**: Medium
- **Notes**: Использовать Xeno Fortify как референс. Добавляет SlowedDown + armor modifier.
- **Reference Files**:
  - `Content.Shared/_RMC14/Xenonids/Fortify/` — Xeno Fortify система
  - `Content.Shared/_RMC14/Xenonids/Crest/` — Xeno Crest Defense (альтернатива)
  - `Resources/Prototypes/_RMC14/Actions/xeno_self_actions.yml` — ActionXenoFortify, ActionXenoToggleCrest

#### Recoil Compensation
- **ID**: `CFActionPowerArmorRecoilComp`
- **Module**: `CFPowerArmorModuleStabilizer`
- **Description**: Убирает отдачу у оружия в руках. Идеально для тяжёлого оружия.
- **Energy Cost**: 0.3/сек (while active)
- **Cooldown**: Toggle (on/off)
- **Implementation**: Medium
- **Notes**: Использовать RMC14 Smartgun recoil compensation. Модифицирует GunComponent.
- **Reference Files**:
  - `Content.Shared/_RMC14/Weapons/Ranged/Recoil/` — система отдачи
  - `Content.Shared/_RMC14/Weapons/Ranged/SmartGun/` — Smartgun recoil comp
  - `Resources/Prototypes/_RMC14/Actions/marine_smartgun_actions.yml` — RMCActionToggleRecoil

#### Power Fist
- **ID**: `CFActionPowerArmorPowerFist`
- **Module**: `CFPowerArmorModulePowerFist`
- **Description**: Следующий удар рукопашной наносит ×3 урона и отбрасывает цель.
- **Energy Cost**: 10 единиц
- **Cooldown**: 12 секунд
- **Implementation**: Medium
- **Notes**: Buff на следующую атаку. Добавляет knockback.
- **Reference Files**:
  - `Content.Shared/_RMC14/Xenonids/Punch/` — Xeno Punch система
  - `Content.Shared/_RMC14/Xenonids/Fling/` — Knockback/Fling механика
  - `Content.Shared/Weapons/Melee/MeleeWeaponComponent.cs` — базовый melee

#### Charge Attack
- **ID**: `CFActionPowerArmorCharge`
- **Module**: `CFPowerArmorModuleRamPlate`
- **Description**: Разбег в направлении (5-6 тайлов), урон и knockdown всем на пути.
- **Energy Cost**: 20 единиц
- **Cooldown**: 15 секунд
- **Implementation**: Hard
- **Notes**: Использовать Xeno Charge как референс. WorldTargetAction.
- **Reference Files**:
  - `Content.Shared/_RMC14/Xenonids/Charge/` — Xeno Charge система
  - `Content.Shared/_RMC14/Xenonids/Headbutt/` — Headbutt (альтернатива)
  - `Resources/Prototypes/_RMC14/Actions/xeno_offense_actions.yml` — ActionXenoCharge, ActionXenoHeadbutt

---

### Категория 3: Защитные системы (Defense)

#### Fire Shield
- **ID**: `CFActionPowerArmorFireShield`
- **Module**: `CFPowerArmorModuleFireRetardant`
- **Description**: Временная защита от огня (15 сек). Не горит, не получает fire damage.
- **Energy Cost**: 25 единиц
- **Cooldown**: 60 секунд
- **Implementation**: Easy
- **Notes**: FireProtection status effect. Полезно в hot zones.
- **Reference Files**:
  - `Content.Shared/_RMC14/Marines/Armor/FireShield/` — RMC Fire Shield
  - `Content.Shared/Atmos/Components/FlammableComponent.cs` — Flammable система
  - `Resources/Prototypes/_RMC14/Actions/marine_specialist_actions.yml` — RMCActionFireShield

#### Rad Shield
- **ID**: `CFActionPowerArmorRadShield`
- **Module**: `CFPowerArmorModuleRadShield`
- **Description**: Включает защиту от радиации.
- **Energy Cost**: 0.5/сек (while active)
- **Cooldown**: Toggle (on/off)
- **Implementation**: Easy
- **Notes**: RadiationProtection modifier. Для Fallout-тематики обязательно.
- **Reference Files**:
  - `Content.Shared/Radiation/Systems/RadiationSystem.cs` — Radiation система
  - `Content.Shared/Radiation/Components/RadiationProtectionComponent.cs` — защита от рад.
  - `Resources/Prototypes/Entities/Clothing/OuterClothing/hardsuits.yml` — примеры RadiationProtection

#### EMP Shield
- **ID**: `CFActionPowerArmorEMPShield`
- **Module**: `CFPowerArmorModuleEMPShield`
- **Description**: Защита от EMP (не отключается при EMP атаках).
- **Energy Cost**: Passive (модуль просто установлен)
- **Cooldown**: —
- **Implementation**: Easy
- **Notes**: Делает броню immune к EMP events.
- **Reference Files**:
  - `Content.Shared/Emp/EmpSystem.cs` — EMP система
  - `Content.Shared/Emp/Components/EmpDisabledComponent.cs` — EMP disable effect
  - `Content.Server/Emp/EmpSystem.cs` — серверная логика EMP

#### Defensive Shield (Energy Barrier)
- **ID**: `CFActionPowerArmorShield`
- **Module**: `CFPowerArmorModuleEnergyShield`
- **Description**: Активирует временный энергощит, поглощающий 100 урона.
- **Energy Cost**: 30 единиц
- **Cooldown**: 45 секунд
- **Implementation**: Hard
- **Notes**: Использовать Xeno Shield system. Визуальный эффект щита.
- **Reference Files**:
  - `Content.Shared/_RMC14/Xenonids/Shield/` — Xeno Shield система
  - `Content.Shared/_RMC14/Xenonids/Fruit/XenoFruitShieldComponent.cs` — Shield mechanics
  - `Resources/Prototypes/_RMC14/Actions/xeno_self_actions.yml` — ActionXenoDefensiveShield, ActionXenoSpikeShield

---

### Категория 4: Утилиты (Utility)

#### Horn / Whistle
- **ID**: `CFActionPowerArmorHorn`
- **Module**: — (встроено в базовую броню)
- **Description**: Громкий сигнал, слышимый на большом расстоянии.
- **Energy Cost**: 1 единица
- **Cooldown**: 3 секунды
- **Implementation**: Easy
- **Notes**: Простой PlaySound. Может быть в базовой комплектации.
- **Reference Files**:
  - `Content.Shared/_RMC14/Whistle/` — RMC Whistle система
  - `Content.Shared/Mech/Equipment/Systems/MechSoundboardSystem.cs` — Mech horn
  - `Resources/Prototypes/_RMC14/Actions/marine_action_items.yml` — RMCActionWhistle

#### Jetpack Boost
- **ID**: `CFActionPowerArmorJetpack`
- **Module**: `CFPowerArmorModuleJetpack`
- **Description**: Кратковременный полёт/прыжок вверх. Перелетает препятствия.
- **Energy Cost**: 30 единиц
- **Cooldown**: 20 секунд
- **Implementation**: Hard
- **Notes**: Gravity manipulation или teleport вверх. Сложная физика.
- **Reference Files**:
  - `Content.Shared/Gravity/GravitySystem.cs` — гравитация
  - `Content.Shared/Movement/Systems/JetpackSystem.cs` — Jetpack система (если есть)
  - `Resources/Prototypes/Actions/types.yml` — ActionGravityJump

#### Grapple Hook
- **ID**: `CFActionPowerArmorGrapple`
- **Module**: `CFPowerArmorModuleGrapple`
- **Description**: Выстреливает крюком, притягивает к точке или притягивает врага.
- **Energy Cost**: 8 единиц
- **Cooldown**: 10 секунд
- **Implementation**: Hard
- **Notes**: WorldTargetAction. Использовать Xeno Abduct как референс для pull механики.
- **Reference Files**:
  - `Content.Shared/_RMC14/Xenonids/Abduct/` — Xeno Abduct (pull enemy)
  - `Content.Shared/_RMC14/Xenonids/TailSeize/` — Tail Seize (pull механика)
  - `Content.Shared/Pulling/Systems/PullingSystem.cs` — базовый Pull
  - `Resources/Prototypes/_RMC14/Actions/xeno_offense_actions.yml` — ActionXenoAbduct, ActionXenoTailSeize

#### Stealth Boy
- **ID**: `CFActionPowerArmorStealth`
- **Module**: `CFPowerArmorModuleStealthBoy`
- **Description**: Временная невидимость (10 сек). Ломается при атаке.
- **Energy Cost**: 20 единиц + 2/сек while active
- **Cooldown**: 90 секунд
- **Implementation**: Medium
- **Notes**: Использовать Ninja cloak / Xeno invisibility. Fallout-каноничный Stealth Boy.
- **Reference Files**:
  - `Content.Shared/_RMC14/Stealth/` — RMC Stealth/Cloak система
  - `Content.Shared/Ninja/Systems/SpaceNinjaSystem.cs` — Ninja Phase Cloak
  - `Content.Shared/_RMC14/Xenonids/Invisibility/` — Xeno Invisibility
  - `Resources/Prototypes/_RMC14/Actions/marine_specialist_actions.yml` — RMCActionToggleCloak
  - `Resources/Prototypes/Actions/ninja.yml` — ActionTogglePhaseCloak

#### Auto-Injector
- **ID**: `CFActionPowerArmorAutoInjector`
- **Module**: `CFPowerArmorModuleAutoDoc`
- **Description**: Автоматически вводит stimpak/медикамент пилоту.
- **Energy Cost**: 5 единиц
- **Cooldown**: 30 секунд
- **Implementation**: Medium
- **Notes**: Нужен storage для медикаментов внутри модуля. Лечит тело пилота в контейнере.
- **Reference Files**:
  - `Content.Shared/_RMC14/Medical/Injector/` — RMC Auto-injector
  - `Content.Shared/Chemistry/EntitySystems/InjectorSystem.cs` — инжекторы
  - `Content.Shared/_RMC14/Medical/Healing/` — healing mechanics

#### VATS Targeting (Advanced)
- **ID**: `CFActionPowerArmorVATS`
- **Module**: `CFPowerArmorModuleVATS`
- **Description**: Замедляет время, показывает % попадания по частям тела.
- **Energy Cost**: 50 единиц
- **Cooldown**: 120 секунд
- **Implementation**: Very Hard
- **Notes**: Потребует кастомный UI и механику aimed shots. Возможно слишком сложно.
- **Reference Files**:
  - `Content.Shared/_RMC14/Projectiles/Aimed/` — RMC Aimed Shot система
  - `Content.Shared/Targeting/` — Body targeting система
  - `Resources/Prototypes/_RMC14/Actions/marine_action_items.yml` — RMCActionAimedShot

---

### Приоритеты реализации

| Приоритет | Модули | Причина |
|-----------|--------|---------|
| **High** | Night Vision, Zoom, Motion Detector | Базовые визорные режимы, легко реализовать |
| **High** | Rad Shield, Fire Shield | Fallout-тематика, простая реализация |
| **Medium** | Dash, Fortify, Recoil Comp | Боевые способности, средняя сложность |
| **Medium** | Horn, Med-HUD | Утилиты, простые |
| **Low** | Jetpack, Grapple, VATS | Сложная реализация, можно отложить |
| **Low** | Stealth Boy, Energy Shield | Балансные проблемы, требует тестирования |

---

### Архитектура модулей

```
CFPowerArmorModuleComponent
├── ModuleType (enum)
├── ActionId (EntProtoId)
├── EnergyDrainPassive (float) — постоянный расход
├── EnergyDrainActive (float) — расход при активации
├── InstallDelay (float)
└── Whitelist (какие PA поддерживают)

При установке модуля:
1. Модуль добавляется в cf-power-armor-modules контейнер
2. Action добавляется пилоту (когда он входит)
3. При выходе пилота — action убирается
4. При удалении модуля — action убирается
```

### Баланс

- Рассмотреть снижение HP
- Настроить energy drain
- Баланс урона рукопашной
- Возможно добавить armor penetration

---

## Связанные системы

- **S.P.E.C.I.A.L.** — статы пилота
- **Experience** — XP и убийства
- **Factions** — репутация пилота
- **Squads** — отряды

---

*Документ создан автоматически на основе анализа кодовой базы.*
