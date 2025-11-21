using Content.Shared._Forge.Environment.Components;
using Content.Shared.GameTicking;
using Content.Shared.Weather;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Environment.Systems;

/// <summary>
///     Weather distribution system that propagates weather data from global controller to maps.
///     Similar to CFMapFogSystem.
///     Manages the base WeatherSystem for activating/deactivating weather with fade in/out.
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

        // Find global controller
        var controllerQuery = EntityQueryEnumerator<CFRoundEnvironmentComponent>();
        if (!controllerQuery.MoveNext(out var controllerUid, out var controller))
            return;

        // Copy state to all maps with CFMapWeatherComponent
        var mapQuery = EntityQueryEnumerator<CFMapWeatherComponent>();
        while (mapQuery.MoveNext(out var mapUid, out var mapComp))
        {
            var dirty = false;

            // Check for weather change
            if (mapComp.CurrentBaseWeatherProto != controller.CurrentBaseWeatherProto)
            {
                mapComp.CurrentBaseWeatherProto = controller.CurrentBaseWeatherProto;
                dirty = true;

                // Activate/deactivate weather via base system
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

                    // SetWeather with endTime = null means infinite weather
                    // (we manage the lifetime ourselves)
                    _weather.SetWeather(mapId, proto, null);

                    // Smooth fade-in is handled by base WeatherSystem
                    // (StartupTime = 15 seconds)
                }
                else
                {
                    // Deactivate weather (smooth fade-out)
                    // SetWeather(null) triggers smooth fade-out (ShutdownTime = 15 seconds)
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

            // TODO: Effect list comparison
            // if (mapComp.CurrentWeatherEffects != controller.CurrentWeatherEffects)

            if (dirty)
                Dirty(mapUid, mapComp);
        }
    }
}
