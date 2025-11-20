# Отчёт по анализу директорий Content.*\_Forge

## `Content.Client\_Forge\Overlays\StencilOverlay.CloudLayer.cs`
- **Назначение.** Маскирует участки карты и рендерит облачный слой.
- **Нарушения/рекомендации.**
  - `component.MaskShaderPrototype` и `component.DrawShaderPrototype` индексируются и создают новые `ShaderInstance` на каждом кадре (стр. 52‑75). Экземпляры не кэшируются и не диспоузятся, что ведёт к постоянным GPU/GC-аллокациям. Следует кэшировать шейдеры (по образцу FogOverlay) и переиспользовать их, либо хотя бы держать `ShaderInstance` как поле частичного класса.

## `Content.Client\_Forge\Environment\Systems\CFFogOverlaySystem.cs`
- **Назначение.** Поддерживает одиночный экземпляр `FogOverlay` на клиенте.
- **Нарушения/рекомендации.** Замечаний не найдено; добавление/удаление оверлея соответствует стандартам.

## `Content.Client\_Forge\RoundSeed\CFRoundSeedSystem.cs`
- **Назначение.** Клиентский фасад поверх общей системы зерна.
- **Нарушения/рекомендации.** Файл пустой, нарушений не выявлено.

## `Content.Client\_Forge\Environment\Overlays\FogOverlay.cs`
- **Назначение.** Рендерит туман с учётом блокеров и параллакса.
- **Нарушения/рекомендации.**
  - Внутри `RenderInRenderTarget` выполняется `worldHandle.DrawRect(worldBounds, Color.Transparent)` (стр. 90‑92), хотя таргет уже очищен аргументом `Color.Transparent`. Вызов фактически ничего не делает (прозрачный цвет с альфой 0 не меняет буфер) и расходует время; его стоит удалить или заменить на явный `Clear`.
  - Строки 93‑178 содержат объёмный журнал размышлений/вопросов, который выбивается из принятого стиля (короткие целевые комментарии). Рекомендуется зачистить блок до пары осмысленных замечаний или вынести пояснения в документацию.

## `Content.Server\_Forge\RoundSeed\CFSetRoundSeedCommand.cs`
- **Назначение.** Админ-команда установки зерна перед стартом раунда.
- **Нарушения/рекомендации.** Проверки аргумента и RunLevel корректны; замечаний нет.

## `Content.Server\_Forge\RoundSeed\CFRoundSeedSystem.cs`
- **Назначение.** Серверное хранение и логирование зерна.
- **Нарушения/рекомендации.** Логика и отчёты администраторам корректны; проблем не выявлено.

## `Content.Server\_Forge\RoundSeed\CFGetRoundSeedCommand.cs`
- **Назначение.** Админ-команда чтения сохранённого зерна.
- **Нарушения/рекомендации.** Замечаний нет.

## `Content.Server\_Forge\Environment\CloudEventTypes.cs`
- **Назначение.** DTO и enum для расписания облаков.
- **Нарушения/рекомендации.** Не обнаружено.

## `Content.Server\_Forge\Environment\Systems\CFRoundEnvironmentSystem.cs`
- **Назначение.** Глобальная симуляция времени суток, температуры, облаков и тумана.
- **Нарушения/рекомендации.**
  - В расчёте текущего дня используется `_startTimeOffset` до взятия `Floor` (стр. 146‑155). Первый день раунда получает длину `cycle*(1 - offset)` и может быть значительно короче/длиннее остальных; последующие смены дня тоже сдвинуты. Стоит вычислять `currentDay` от `elapsed / _cycleDuration`, а смещение применять только к `normalizedTime` (например, через `normalized = (totalDaysRaw + offset) % 1f`).
  - При генерации облачных событий каждый день заново выделяется `new List<CloudEvent>` и присваивается `_todaysCloudEvents` (стр. 238‑303), хотя список уже очищен. Это заставляет GC собирать списки ежедневно. Лучше наполнять `_todaysCloudEvents` напрямую, избегая повторных аллокаций.

## `Content.Server\_Forge\Environment\Systems\CFMapTemperatureSystem.cs`
- **Назначение.** Копирует температуру контроллера на карты и в атмосферу.
- **Нарушения/рекомендации.** Логика синхронизации корректна, доп. замечаний нет.

## `Content.Server\_Forge\Environment\Systems\CFMapFogSystem.cs`
- **Назначение.** Распространяет состояние тумана по картам.
- **Нарушения/рекомендации.**
  - Файл вызывает `MathHelper.CloseTo` (стр. 56), но не импортирует `Robust.Shared.Maths`, из-за чего проект не компилируется. Необходимо добавить `using Robust.Shared.Maths;`.

## `Content.Server\_Forge\Environment\Systems\CFMapDayNightSystem.cs`
- **Назначение.** Распространяет время суток и управляет `LightCycle`.
- **Нарушения/рекомендации.**
  - Поле `PendingLightCycleInit` компонента `CFMapDayNightComponent` (см. Content.Shared\_Forge\Environment\Components\CFMapDayNightComponent.cs:55‑58) нигде не читается и не записывается. Такой "мертвый" флаг нарушает согласованность API. Следует либо реализовать отложенную инициализацию, либо удалить поле.

## `Content.Server\_Forge\Environment\Systems\CFMapCloudSystem.cs`
- **Назначение.** Распространяет состояние облаков по картам.
- **Нарушения/рекомендации.**
  - Сравнение `CloudOpacity` и `CloudDrift` выполняется через точное `!=` (стр. 50‑66). Из‑за накопившихся погрешностей при линейном фейде компонент может помечаться грязным каждый тик и слать лишние сетевые апдейты. Рекомендуется использовать `MathHelper.CloseTo` / `Vector2.NearlyEqual`.

## `Content.Server\_Forge\Environment\Commands\CFGetTemperatureCommand.cs`
- **Назначение.** Админ-команда чтения температуры.
- **Нарушения/рекомендации.**
  - Команда берёт значение с первого попавшегося `CFMapTemperatureComponent` (стр. 21‑27). При наличии нескольких карт результат зависит от порядка перечисления. Стоит добавить идентификатор карты в аргументы либо хотя бы выводить, с какого объекта взяты данные.

## `Content.Server\_Forge\Environment\Commands\CFDayTimeCommands.cs`
- **Назначение.** Админ-команды получения текущего дня/фазы.
- **Нарушения/рекомендации.**
  - `CFDayTimeCommandHelper.TryGetEnvironment` каждый вызов делает `IoCManager.Resolve<IEntityManager>()` и сканирует все `CFRoundEnvironmentComponent` (стр. 32‑35). При большом количестве сущностей это избыточно. Команды можно переписать через внедрённую зависимость на систему/EntityManager и переиспользовать ссылку.

## `Content.Shared\_Forge\RoundSeed\CFSharedRoundSeedSystem.cs`
- **Назначение.** Общая логика получения зерна.
- **Нарушения/рекомендации.** Замечаний нет.

## `Content.Shared\_Forge\RoundSeed\CFRoundSeedComponent.cs`
- **Назначение.** Сетевой компонент зерна.
- **Нарушения/рекомендации.** Не обнаружено.

## `Content.Shared\_Forge\Environment\BiomePrototype.cs`
- **Назначение.** Прототип настроек биома.
- **Нарушения/рекомендации.** Нет.

## `Content.Shared\_Forge\Environment\CFDayPhase.cs`
- **Назначение.** Перечисление фаз дня.
- **Нарушения/рекомендации.** Нет.

## `Content.Shared\_Forge\Environment\Components\CFRoundEnvironmentComponent.cs`
- **Назначение.** Сетевой снимок глобального окружения.
- **Нарушения/рекомендации.** Нет.

## `Content.Shared\_Forge\Environment\Components\CFMapTemperatureComponent.cs`
- **Назначение.** Хранит температуру карты.
- **Нарушения/рекомендации.** Нет.

## `Content.Shared\_Forge\Environment\Components\CFMapFogComponent.cs`
- **Назначение.** Хранит состояние тумана карты.
- **Нарушения/рекомендации.** Нет.

## `Content.Shared\_Forge\Environment\Components\CFMapDayNightComponent.cs`
- **Назначение.** Хранит текущие время/фазу дня и настройки LightCycle.
- **Нарушения/рекомендации.**
  - Поле `PendingLightCycleInit` (стр. 55‑58) нигде не используется, хотя экспортируется в VV. Это признак незавершённой функциональности; поле стоит удалить или начать использовать совместно с `CFMapDayNightSystem`.

## `Content.Shared\_Forge\Environment\Components\CFMapCloudComponent.cs`
- **Назначение.** Хранит состояние облаков и настройки визуализации.
- **Нарушения/рекомендации.** Замечаний нет.

## Общий вывод
1. Основные технические риски: создание шейдеров каждый кадр в `StencilOverlay.CloudLayer`, неверная длина первого дня и лишние аллокации в `CFRoundEnvironmentSystem`, отсутствие нужного `using` в `CFMapFogSystem`, а также неиспользуемые/незавершённые флаги (`PendingLightCycleInit`).
2. Оптимизации: минимизировать выделения (кэш шейдеров, переиспользование списков, толерантные сравнения float) и убрать лишние операции очистки/комментарии.
3. После правок рекомендуется прогнать интеграционные проверки (смена дня, туман/облака, админ-команды температуры/времени) и убедиться, что клиенты получают корректные компоненты.
