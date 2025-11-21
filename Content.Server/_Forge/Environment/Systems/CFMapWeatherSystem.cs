using Content.Shared._Forge.Environment.Components;
using Content.Shared.GameTicking;
using Content.Shared.Weather;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Environment.Systems;

/// <summary>
///     Система распространения погоды с глобального контроллера на карты.
///     Аналогична CFMapFogSystem.
///     Управляет базовой WeatherSystem для активации/деактивации погоды с fade in/out.
/// </summary>
public sealed class CFMapWeatherSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly SharedWeatherSystem _weather = default!;
    [Dependency] private readonly MapSystem _mapSystem = default!;
    [Dependency] private readonly IPrototypeManager _protoManager = default!;

    private TimeSpan _nextUpdate;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    private void OnRoundRestart(RoundRestartCleanupEvent ev)
    {
        _nextUpdate = TimeSpan.Zero;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // Throttle updates to once per second
        var curTime = _timing.CurTime;
        if (curTime < _nextUpdate)
            return;

        _nextUpdate = curTime + TimeSpan.FromSeconds(1.0);

        // Найти глобальный контроллер
        var controllerQuery = EntityQueryEnumerator<CFRoundEnvironmentComponent>();
        if (!controllerQuery.MoveNext(out var controllerUid, out var controller))
            return;

        // Скопировать состояние на все карты с CFMapWeatherComponent
        var mapQuery = EntityQueryEnumerator<CFMapWeatherComponent>();
        while (mapQuery.MoveNext(out var mapUid, out var mapComp))
        {
            var dirty = false;

            // Проверка смены погоды
            if (mapComp.CurrentBaseWeatherProto != controller.CurrentBaseWeatherProto)
            {
                mapComp.CurrentBaseWeatherProto = controller.CurrentBaseWeatherProto;
                dirty = true;

                // Активировать/деактивировать погоду через базовую систему
                var mapId = Transform(mapUid).MapID;
                if (!_mapSystem.MapExists(mapId))
                    continue;

                if (controller.CurrentBaseWeatherProto != null)
                {
                    if (!_protoManager.TryIndex(controller.CurrentBaseWeatherProto.Value, out WeatherPrototype? proto))
                    {
                        Log.Error($"Failed to load weather prototype: {controller.CurrentBaseWeatherProto}");
                        continue;
                    }

                    // SetWeather с endTime = null означает бесконечную погоду
                    // (мы сами управляем временем жизни)
                    _weather.SetWeather(mapId, proto, null);

                    // Плавное появление обеспечивается базовой WeatherSystem
                    // (StartupTime = 15 seconds)
                }
                else
                {
                    // Деактивировать погоду (плавное затухание)
                    // SetWeather(null) запускает плавное затухание (ShutdownTime = 15 seconds)
                    _weather.SetWeather(mapId, null, null);
                }
            }

            if (mapComp.CurrentWeatherName != controller.CurrentWeatherName)
            {
                mapComp.CurrentWeatherName = controller.CurrentWeatherName;
                dirty = true;
            }

            if (mapComp.CurrentWeatherDescription != controller.CurrentWeatherDescription)
            {
                mapComp.CurrentWeatherDescription = controller.CurrentWeatherDescription;
                dirty = true;
            }

            if (mapComp.WeatherActive != controller.WeatherActive)
            {
                mapComp.WeatherActive = controller.WeatherActive;
                dirty = true;
            }

            // TODO: сравнение Effect списков
            // if (mapComp.CurrentWeatherEffects != controller.CurrentWeatherEffects)

            if (dirty)
                Dirty(mapUid, mapComp);
        }
    }
}
