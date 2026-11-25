# Тестирование плавильной печи (CF Smelting Furnace)

## Быстрый старт

```
# Спавн печи
spawn CFSmeltingFurnace

# Спавн топлива
spawn CFFuelTest

# Спавн материалов для плавки
spawn CFShavingsGold
```

---

## Сущности для спавна

### Печи
| ID | Описание | SmeltRate |
|----|----------|-----------|
| `CFSmeltingFurnace` | Стандартная печь | 5u/сек |
| `CFSmeltingFurnaceTest` | Быстрая печь (для тестов) | 50u/сек |
| `CFSmeltingFurnaceAdvanced` | Продвинутая печь (высокая температура) | 5u/сек |

### Топливо
| ID | Время горения | Множитель нагрева |
|----|---------------|-------------------|
| `CFFuelWood` | 20 сек | 0.8x |
| `CFFuelCoal` | 60 сек | 1.5x |
| `CFFuelCharcoal` | 45 сек | 1.2x |
| `CFFuelPlasma` | 90 сек | 2.5x |
| `CFFuelTest` | 300 сек | 10x (для тестов) |

### Металлическая стружка (Stackable, maxCount: 30)
| ID | Содержимое | meltingPoint |
|----|------------|--------------|
| `CFShavingsGold` | 10u FalloutAurum | ~1065K |
| `CFShavingsGoldSmall` | 5u FalloutAurum | ~1065K |
| `CFShavingsGoldLarge` | 20u FalloutAurum | ~1065K |
| `CFShavingsIron` | 10u RMCIron | - (всегда molten) |
| `CFShavingsCopper` | 10u RMCCopper | - (всегда molten) |
| `CFShavingsAluminum` | 10u RMCAluminum | - (всегда molten) |
| `CFShavingsMixed` | 10u Iron + 10u Copper + 5u Gold | Частично |

---

## Как работает непрерывная плавка

⚠️ **ВАЖНО**: Система использует **непрерывную плавку**, а не кнопку "Smelt All".

### Механика:
1. Предметы в Input плавятся **автоматически** пока печь горячая
2. Реагенты переносятся в Crucible со скоростью `SmeltRatePerSecond` (по умолчанию 5u/сек)
3. **Стек уменьшается визуально**: 30 → 29 → 28 → ... → 0 (удаляется)
4. **Предметы нельзя достать** из печи после вставки — они "committed"
5. Плавка начинается когда температура > AmbientTemperature + 10K (~303K)

### Пример со стандартной печью (5u/сек):
```
Предмет: Gold Shavings x30 (каждый = 10u FalloutAurum)
Общий объём: 30 × 10u = 300u

Время 0с:  Stack = 30, Crucible = 0u
Время 2с:  Stack = 29, Crucible = 10u   (один предмет переплавлен)
Время 4с:  Stack = 28, Crucible = 20u
...
Время 60с: Stack = 0 (удалён), Crucible = 300u
```

---

## Базовый сценарий тестирования

### 1. Запуск печи
1. `spawn CFSmeltingFurnaceTest` (быстрая печь)
2. `spawn CFFuelTest`
3. Открыть печь (клик ПКМ)
4. Взять топливо в руку → "Insert Fuel"
5. Нажать "Ignite"
6. **Проверить:** Температура растёт (500K/сек на тестовой печи)

### 2. Плавка материалов (АВТОМАТИЧЕСКАЯ)
1. `spawn CFShavingsGold`
2. Взять стружку → "Insert Input"
3. **Наблюдать:**
   - Стек уменьшается: 30 → 29 → 28...
   - Реагент появляется в Crucible
   - Попытка достать предмет выдаёт ошибку: "Input items cannot be removed"

### 3. Отливка слитка
1. Дождаться нагрева выше точки плавления золота (~1065K)
2. Выбрать рецепт "Gold Ingot" (требует 10u FalloutAurum)
3. Нажать "Cast"
4. **Проверить:** Слиток выпал рядом с печью

---

## Команды для копирования

```bash
# Полный тестовый набор (быстрая печь)
spawn CFSmeltingFurnaceTest
spawn CFFuelTest
spawn CFShavingsGold
spawn CFShavingsGoldLarge
spawn CFShavingsIron
spawn CFShavingsCopper
spawn CFShavingsMixed
```

---

## Рецепты отливки

| Рецепт | Требуется | Результат | Min Temp |
|--------|-----------|-----------|----------|
| Gold Ingot | 10u FalloutAurum | FalloutIngotAurum1 | ~1065K |
| Gold Nugget | 5u FalloutAurum | FalloutIngotAurum1 | ~1065K |
| Iron Bar (Test) | 10u RMCIron | SheetSteel1 | 0K |
| Copper Bar (Test) | 10u RMCCopper | SheetSteel1 | 0K |
| Bronze (Test) | 5u Copper + 5u Iron | 2x SheetSteel1 | 0K |
| Gold Coin (Test) | 2u FalloutAurum | SpaceCash100 | ~1065K |

---

## Технические детали

### Компоненты сущности печи:
- `CFSmeltingFurnaceComponent` — основная логика
- `CFSmeltingFurnaceActiveComponent` — маркер активной печи (оптимизация)
- `CFSmeltingProducingComponent` — маркер процесса отливки

### Ключевые поля CFSmeltingFurnaceComponent:
| Поле | Описание | Default |
|------|----------|---------|
| `smeltRatePerSecond` | Скорость плавки (u/сек) | 5.0 |
| `heatingRate` | Скорость нагрева (K/сек) | 50.0 |
| `coolingRate` | Скорость охлаждения (K/сек) | 10.0 |
| `maxTemperature` | Максимальная температура (K) | 2500 |
| `crucibleMaxVolume` | Объём тигля (u) | 100 |
| `castTime` | Время отливки (сек) | 3.0 |

### Компоненты смельтящегося предмета:
- `CFSmeltableComponent` — помечает предмет как плавящийся
- `SolutionContainerManager` — содержит реагенты
- `StackComponent` — для стекируемых предметов
