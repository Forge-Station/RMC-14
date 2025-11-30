using System.Linq;
using System.Numerics;
using Robust.Shared.Prototypes;
using Content.Server._Forge.RoundSeed;
using Content.Shared._Forge.Environment;
using Content.Shared._Forge.Environment.Components;
using Content.Shared.GameTicking;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Environment.Systems;

/// <summary>
///     Global environment controller system.
///     Manages time of day, temperature, and cloud states for the entire round.
///     All calculations are deterministic based on round seed.
/// </summary>
public sealed class CFRoundEnvironmentSystem : EntitySystem
{
    [Dependency] private readonly CFRoundSeedSystem _roundSeed = null!;
    [Dependency] private readonly IGameTiming _timing = null!;
    [Dependency] private readonly IPrototypeManager _proto = null!;

    private EntityUid? _controllerUid;
    private CFRoundEnvironmentComponent? _controller;
    private BiomePrototype? _biome;
    private int _cachedRoundSeed;
    private bool _initialized;

    private TimeSpan _nextUpdate;
    private TimeSpan _lastUpdate;
    private TimeSpan _roundStartTime;
    private TimeSpan _cycleDuration;
    private Vector2 _cloudDrift;
    private float _startTimeOffset;
    private float _dailyTemperatureJitter;

    // Server-only cloud state
    private readonly List<CloudEvent> _todaysCloudEvents = new();
    private CFCloudLayerPhase _cloudPhase = CFCloudLayerPhase.Inactive;
    private int _currentCloudEventIndex = -1;
    private bool _fogDesired;
    private Vector2 _fogDrift = Vector2.Zero;

    // Server-only weather state
    private readonly List<CFWeatherEvent> _todaysWeatherEvents = new();
    private int _currentWeatherEventIndex = -1;
    private ProtoId<Content.Shared.Weather.WeatherPrototype>? _currentBaseWeatherProto;
    private string _currentWeatherName = string.Empty;
    private string _currentWeatherDescription = string.Empty;
    private IReadOnlyList<string> _currentWeatherEffects = Array.Empty<string>();
    private bool _weatherActive;
    private string _clearWeatherName = string.Empty;
    private string _clearWeatherDescription = string.Empty;
    private const string ClearWeatherId = "CFClear";

    /// <summary>
    ///     Weather event structure for deterministic daily generation.
    /// </summary>
    private struct CFWeatherEvent
    {
        public float StartTime;   // Normalized start time [0.0-1.0)
        public float EndTime;     // Normalized end time [0.0-1.0)
        public ProtoId<CFWeatherPrototype> WeatherProtoId;
    }

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CFRoundEnvironmentComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    private void OnRoundRestart(RoundRestartCleanupEvent ev)
    {
        _controllerUid = null;
        _controller = null;
        _biome = null;
        _cachedRoundSeed = 0;
        _initialized = false;
        _cloudDrift = Vector2.Zero;
        _startTimeOffset = 0f;
        _dailyTemperatureJitter = 0f;
        _nextUpdate = TimeSpan.Zero;
        _lastUpdate = TimeSpan.Zero;
        _todaysCloudEvents.Clear();
        _cloudPhase = CFCloudLayerPhase.Inactive;
        _currentCloudEventIndex = -1;

        // Weather cleanup
        _todaysWeatherEvents.Clear();
        _currentWeatherEventIndex = -1;
        _currentBaseWeatherProto = null;
        _currentWeatherName = string.Empty;
        _currentWeatherDescription = string.Empty;
        _currentWeatherEffects = Array.Empty<string>();
        _weatherActive = false;
    }

    private void OnStartup(EntityUid uid, CFRoundEnvironmentComponent component, ref ComponentStartup args)
    {
        if (_initialized)
        {
            Log.Warning(Loc.GetString("environment-system-multiple-controllers", ("entity", ToPrettyString(uid))));
            return;
        }

        _controllerUid = uid;
        _controller = component;

        // Load biome settings
        if (!_proto.TryIndex(component.Biome, out _biome))
        {
            Log.Warning($"Unknown biome '{component.Biome}', falling back to Temperate");
            if (!_proto.TryIndex("Temperate", out _biome))
            {
                Log.Error("Fallback biome 'Temperate' not found!");
                return;
            }
        }

        // Get round seed for determinism
        var (seed, _, _) = _roundSeed.EnsureSeed();
        _cachedRoundSeed = seed;

        // Initialize deterministic RNG
        var rng = new Random(_cachedRoundSeed);

        // Deterministic start time offset (random time of day)
        _startTimeOffset = rng.NextFloat(0f, 1f);

        // Deterministic cycle duration (with small variance based on seed)
        var durationVariance = rng.NextFloat(-_biome.DayDurationJitter, _biome.DayDurationJitter);
        var cycleDurationMinutes = _biome.DayDurationMinutes + durationVariance;
        _cycleDuration = TimeSpan.FromMinutes(Math.Max(5f, cycleDurationMinutes));

        // Store cycle duration in component for LightCycle synchronization
        component.CycleDurationMinutes = (float)_cycleDuration.TotalMinutes;

        // Deterministic cloud drift
        var driftAngle = rng.NextFloat(0f, MathF.Tau);
        var driftSpeed = rng.NextFloat(0.6f, 1.2f);
        _cloudDrift = new Vector2(MathF.Cos(driftAngle), MathF.Sin(driftAngle)) * driftSpeed;

        _roundStartTime = _timing.CurTime;
        _lastUpdate = _roundStartTime;
        _initialized = true;

        Log.Info(Loc.GetString("environment-system-initialized",
            ("biome", component.Biome),
            ("seed", _cachedRoundSeed),
            ("offset", _startTimeOffset.ToString("F2")),
            ("duration", _cycleDuration.TotalMinutes.ToString("F1"))));

        // Cache clear weather localization once
        if (_proto.TryIndex<CFWeatherPrototype>(ClearWeatherId, out var clearProto))
        {
            _clearWeatherName = Loc.GetString(clearProto.Name);
            _clearWeatherDescription = Loc.GetString(clearProto.Description);
        }
        else
        {
            Log.Warning($"Clear weather prototype '{ClearWeatherId}' not found; default clear labels will be empty.");
        }
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (!_initialized || _controller == null || _biome == null)
            return;

        // Throttle updates to once per second
        var curTime = _timing.CurTime;
        if (curTime < _nextUpdate)
            return;

        _nextUpdate = curTime + TimeSpan.FromSeconds(1.0);
        var updateDelta = (float)(curTime - _lastUpdate).TotalSeconds;
        _lastUpdate = curTime;

        // Calculate current time
        var elapsed = curTime - _roundStartTime;
        var totalDaysRaw = elapsed / _cycleDuration;

        // Apply start time offset to both day and phase so midnight aligns with day boundaries.
        var totalDaysShifted = totalDaysRaw + _startTimeOffset;
        var currentDay = (long)Math.Floor(totalDaysShifted) + 1;
        var dayProgress = totalDaysShifted - Math.Floor(totalDaysShifted);
        var normalizedTime = (float)dayProgress;

        // Calculate hour and minute over a 24h day
        const float minutesPerDay = 24f * 60f;
        var currentMinuteOfDay = normalizedTime * minutesPerDay;
        var hour = (int)(currentMinuteOfDay / 60) % 24;
        var minute = (int)(currentMinuteOfDay % 60);

        // Calculate phase based on time of day (8 phases)
        var phase = GetPhase(hour, minute);

        // Update cloud state (must be done before temperature calculation to ensure correct daily jitter)
        if (currentDay != _controller.CurrentDay)
        {
            GenerateCloudEventsForDay(currentDay);
        }

        UpdateCloudState(normalizedTime, updateDelta);
        UpdateFogState(phase, updateDelta);
        UpdateWeatherState(currentDay, normalizedTime);

        // Calculate temperature (sinusoidal variation, peak around midday)
        // Must be after GenerateCloudEventsForDay to use correct _dailyTemperatureJitter
        var seasonal = (float)Math.Sin((normalizedTime - 0.25f) * Math.Tau);
        var temperature = _biome.TemperatureBase + _biome.TemperatureAmplitude * seasonal + _dailyTemperatureJitter;

        // Write computed state to component
        var dirty = false;

        if (_controller.CurrentDay != currentDay)
        {
            _controller.CurrentDay = currentDay;
            dirty = true;
        }

        if (_controller.CurrentHour != hour)
        {
            _controller.CurrentHour = hour;
            dirty = true;
        }

        if (_controller.CurrentMinute != minute)
        {
            _controller.CurrentMinute = minute;
            dirty = true;
        }

        if (!MathHelper.CloseTo(_controller.NormalizedTime, normalizedTime))
        {
            _controller.NormalizedTime = normalizedTime;
            dirty = true;
        }

        if (_controller.CurrentPhase != phase)
        {
            _controller.CurrentPhase = phase;
            dirty = true;
        }

        if (!MathHelper.CloseTo(_controller.CurrentTemperature, temperature))
        {
            _controller.CurrentTemperature = temperature;
            dirty = true;
        }

        if (_controller.CloudDrift != _cloudDrift)
        {
            _controller.CloudDrift = _cloudDrift;
            dirty = true;
        }

        if (dirty && _controllerUid != null)
        {
            Dirty(_controllerUid.Value, _controller);
        }
    }

    /// <summary>
    ///     Generates deterministic cloud events for the given day.
    /// </summary>
    private void GenerateCloudEventsForDay(long dayNumber)
    {
        if (_controller == null || _biome == null)
            return;

        _todaysCloudEvents.Clear();
        _currentCloudEventIndex = -1;

        // Create deterministic seed for clouds
        var daySeed = MakeSeed(_cachedRoundSeed, dayNumber, SeedCategory.Clouds);
        var rng = new Random(daySeed);

        // Determine number of events
        var targetEventCount = rng.Next(_biome.CloudMinEvents, _biome.CloudMaxEvents + 1);

        // Reuse existing list to avoid daily allocations
        var maxAttempts = targetEventCount * 3; // Allow multiple retries to handle overlaps
        var attempts = 0;

        for (var i = 0; i < targetEventCount && attempts < maxAttempts; attempts++)
        {
            var duration = (float)(rng.NextDouble() * (_biome.CloudMaxDuration - _biome.CloudMinDuration) + _biome.CloudMinDuration);
            duration = MathHelper.Clamp(duration, _biome.CloudMinDuration, 1.0f);

            float startTime, endTime;
            if (duration >= 1.0f)
            {
                startTime = 0f;
                endTime = 1.0f;
            }
            else
            {
                var maxStartTime = 1f - duration;
                startTime = (float)rng.NextDouble() * maxStartTime;
                endTime = startTime + duration;
            }

            // Check for overlap
            var overlaps = false;
            foreach (var existingEvent in _todaysCloudEvents)
            {
                if (!(endTime <= existingEvent.StartTime || startTime >= existingEvent.EndTime))
                {
                    overlaps = true;
                    break;
                }
            }

            if (!overlaps)
            {
                _todaysCloudEvents.Add(new CloudEvent
                {
                    StartTime = startTime,
                    EndTime = endTime
                });
                i++; // Successfully added event
            }
        }

        if (_todaysCloudEvents.Count < targetEventCount)
        {
            Log.Debug(Loc.GetString("environment-system-cloud-overlap",
                ("target", targetEventCount),
                ("actual", _todaysCloudEvents.Count),
                ("day", dayNumber)));
        }

        // Sort by start time
        _todaysCloudEvents.Sort((a, b) => a.StartTime.CompareTo(b.StartTime));

        // Daily cloud drift (separate from initial round drift)
        var cloudDriftAngle = rng.NextFloat(0f, MathF.Tau);
        var cloudDriftSpeed = rng.NextFloat(0.6f, 1.2f);
        _cloudDrift = new Vector2(MathF.Cos(cloudDriftAngle), MathF.Sin(cloudDriftAngle)) * cloudDriftSpeed;

        // Separate RNG for fog drift (independent from clouds)
        var fogSeed = MakeSeed(_cachedRoundSeed, dayNumber, SeedCategory.Fog);
        var fogRng = new Random(fogSeed);
        var driftAngle = fogRng.NextFloat(0f, MathF.Tau);
        var driftSpeed = fogRng.NextFloat(0.05f, 0.25f);
        _fogDrift = new Vector2(MathF.Cos(driftAngle), MathF.Sin(driftAngle)) * driftSpeed;

        // Separate RNG for temperature jitter (independent from clouds)
        var tempSeed = MakeSeed(_cachedRoundSeed, dayNumber, SeedCategory.Temperature);
        var tempRng = new Random(tempSeed);
        _dailyTemperatureJitter = (float)((tempRng.NextDouble() * 2 - 1) * _biome.TemperatureJitter);

        Log.Debug(Loc.GetString("environment-system-cloud-events-generated",
            ("count", _todaysCloudEvents.Count),
            ("day", dayNumber),
            ("jitter", _dailyTemperatureJitter.ToString("F2"))));
    }

    /// <summary>
    ///     Updates cloud state based on scheduled events.
    /// </summary>
    private void UpdateCloudState(float normalizedTime, float deltaTime)
    {
        if (_controller == null || _biome == null)
            return;

        // Find active event
        var activeEventIndex = -1;
        for (var i = 0; i < _todaysCloudEvents.Count; i++)
        {
            var evt = _todaysCloudEvents[i];
            if (normalizedTime >= evt.StartTime && normalizedTime < evt.EndTime)
            {
                activeEventIndex = i;
                break;
            }
        }

        var shouldBeActive = activeEventIndex != -1;

        // Track event changes
        if (activeEventIndex != _currentCloudEventIndex)
        {
            _currentCloudEventIndex = activeEventIndex;
            if (shouldBeActive && _cloudPhase == CFCloudLayerPhase.FadingOut)
            {
                // Resume fading in when a new event starts while we were fading out
                _cloudPhase = CFCloudLayerPhase.FadingIn;
            }
        }

        var dirty = false;

        // Update phase
        switch (_cloudPhase)
        {
            case CFCloudLayerPhase.Inactive:
                if (!MathHelper.CloseTo(_controller.CloudOpacity, 0f))
                {
                    _controller.CloudOpacity = 0f;
                    dirty = true;
                }

                if (_controller.CloudsActive)
                {
                    _controller.CloudsActive = false;
                    dirty = true;
                }

                if (shouldBeActive)
                {
                    _cloudPhase = CFCloudLayerPhase.FadingIn;
                    _controller.CloudsActive = true;
                    _controller.CloudOpacity = 0f;
                    dirty = true;
                }
                break;

            case CFCloudLayerPhase.FadingIn:
                dirty |= UpdateFade(_controller, deltaTime, _biome.CloudFadeInSeconds, increasing: true);

                if (!shouldBeActive)
                {
                    _cloudPhase = CFCloudLayerPhase.FadingOut;
                    dirty = true;
                }
                else if (MathHelper.CloseTo(_controller.CloudOpacity, 1f) || _biome.CloudFadeInSeconds <= 0f)
                {
                    _controller.CloudOpacity = 1f;
                    _cloudPhase = CFCloudLayerPhase.Active;
                    dirty = true;
                }
                break;

            case CFCloudLayerPhase.Active:
                _controller.CloudOpacity = 1f;

                if (!shouldBeActive)
                {
                    _cloudPhase = CFCloudLayerPhase.FadingOut;
                    dirty = true;
                }
                break;

            case CFCloudLayerPhase.FadingOut:
                dirty |= UpdateFade(_controller, deltaTime, _biome.CloudFadeOutSeconds, increasing: false);

                if (shouldBeActive)
                {
                    _cloudPhase = CFCloudLayerPhase.FadingIn;
                    dirty = true;
                }
                else if (_biome.CloudFadeOutSeconds <= 0f || _controller.CloudOpacity <= 0f)
                {
                    _controller.CloudOpacity = 0f;
                    _controller.CloudsActive = false;
                    _cloudPhase = CFCloudLayerPhase.Inactive;
                    dirty = true;
                }
                break;
        }

        if (dirty && _controllerUid != null)
        {
            Dirty(_controllerUid.Value, _controller);
        }
    }

    private void UpdateFogState(CFDayPhase phase, float deltaTime)
    {
        if (_controller == null || _biome == null || _controllerUid == null)
            return;

        // Desired fog active window: Dawn and Morning only (day excluded)
        _fogDesired = phase == CFDayPhase.Dawn || phase == CFDayPhase.Morning;
        // TODO Forge: integrate with weather system (e.g., fog after rain)

        var dirty = false;

        // Set fog color from biome
        _controller.FogColor = _biome.FogColor;
        if (_controller.FogDrift != _fogDrift)
        {
            _controller.FogDrift = _fogDrift;
            dirty = true;
        }

        var targetAlpha = _fogDesired ? _biome.FogMaxAlpha : _biome.FogMinAlpha;
        var fadeDuration = _fogDesired ? _biome.FogFadeInSeconds : _biome.FogFadeOutSeconds;

        if (fadeDuration <= 0f)
        {
            dirty |= !MathHelper.CloseTo(_controller.FogOpacity, targetAlpha);
            _controller.FogOpacity = targetAlpha;
        }
        else
        {
            var current = _controller.FogOpacity;
            var delta = deltaTime / fadeDuration * (targetAlpha - current);
            var next = MathHelper.Clamp(current + delta, 0f, 1f);
            if (!MathHelper.CloseTo(next, current))
            {
                _controller.FogOpacity = next;
                dirty = true;
            }
        }

        var activeNow = _controller.FogOpacity > 0.001f;
        if (_controller.FogActive != activeNow)
        {
            _controller.FogActive = activeNow;
            dirty = true;
        }

        if (dirty)
            Dirty(_controllerUid.Value, _controller);
    }

    private bool UpdateFade(CFRoundEnvironmentComponent component, float deltaTime, float duration, bool increasing)
    {
        if (duration <= 0f)
        {
            component.CloudOpacity = increasing ? 1f : 0f;
            return true;
        }

        var delta = deltaTime / duration;
        var previous = component.CloudOpacity;
        component.CloudOpacity = MathHelper.Clamp01(component.CloudOpacity + (increasing ? delta : -delta));
        component.CloudsActive = true;
        return !MathHelper.CloseTo(previous, component.CloudOpacity);
    }

    // ===== WEATHER GENERATION =====

    /// <summary>
    ///     Generates deterministic weather events for the given day.
    ///     Similar to GenerateCloudEventsForDay().
    /// </summary>
    private void GenerateWeatherEventsForDay(long dayNumber)
    {
        if (_controller == null || _biome == null)
            return;

        _todaysWeatherEvents.Clear();
        _currentWeatherEventIndex = -1;

        // If weather group is not set, skip
        if (string.IsNullOrEmpty(_biome.WeatherGroup))
            return;

        // Load weather group
        if (!_proto.TryIndex<CFWeatherGroupPrototype>(_biome.WeatherGroup, out var weatherGroup))
        {
            Log.Warning($"Unknown weather group '{_biome.WeatherGroup}'");
            return;
        }

        Log.Debug($"Using weather group '{_biome.WeatherGroup}' ({Loc.GetString(weatherGroup.Name)}) - {Loc.GetString(weatherGroup.Description)}");

        // Optimization: cache TotalWeight if not yet cached
        if (weatherGroup.TotalWeight == 0)
        {
            weatherGroup.CacheFields();
        }

        // Pool for selection: ignore "clear" so it doesn't take up an event slot.
        var weatherPool = new List<CFWeatherTypeWeight>(weatherGroup.WeatherTypes.Count);
        var filteredTotalWeight = 0;
        foreach (var wt in weatherGroup.WeatherTypes)
        {
            if (wt.Id == ClearWeatherId)
                continue;
            weatherPool.Add(wt);
            filteredTotalWeight += wt.Weight;
        }

        if (filteredTotalWeight <= 0)
        {
            Log.Warning($"Weather group '{_biome.WeatherGroup}' has no selectable weather (all weights zero or only clear).");
            return;
        }

        // Create deterministic seed for this day (category Weather)
        var daySeed = MakeSeed(_cachedRoundSeed, dayNumber, SeedCategory.Weather);
        var rng = new Random(daySeed);

        // Determine number of events
        var targetEventCount = rng.Next(_biome.WeatherMinEventsPerDay, _biome.WeatherMaxEventsPerDay + 1);

        if (targetEventCount == 0)
        {
            Log.Debug($"No weather events for day {dayNumber}");
            return;
        }

        // Generation with attempts to avoid overlaps
        var maxAttempts = targetEventCount * 3;
        var attempts = 0;

        for (var i = 0; i < targetEventCount && attempts < maxAttempts; attempts++)
        {
            // Select weather type with weights
            var selectedWeatherProto = SelectWeatherWithWeights(weatherPool, filteredTotalWeight, rng);

            // Determine duration (normalized day fraction)
            var durationNormalized = rng.NextFloat(_biome.WeatherMinDuration, _biome.WeatherMaxDuration);
            durationNormalized = MathHelper.Clamp(durationNormalized, 0.01f, 1.0f);

            float startTime, endTime;
            if (durationNormalized >= 1.0f)
            {
                startTime = 0f;
                endTime = 1.0f;
            }
            else
            {
                var maxStartTime = 1f - durationNormalized;
                startTime = rng.NextFloat(0f, maxStartTime);
                endTime = startTime + durationNormalized;
            }

            // Check for overlaps
            var overlaps = false;
            foreach (var existingEvent in _todaysWeatherEvents)
            {
                if (!(endTime <= existingEvent.StartTime || startTime >= existingEvent.EndTime))
                {
                    overlaps = true;
                    break;
                }
            }

            if (!overlaps)
            {
                _todaysWeatherEvents.Add(new CFWeatherEvent
                {
                    StartTime = startTime,
                    EndTime = endTime,
                    WeatherProtoId = selectedWeatherProto
                });
                i++;
            }
        }

        // Sort by start time
        _todaysWeatherEvents.Sort((a, b) => a.StartTime.CompareTo(b.StartTime));

        Log.Debug($"Generated {_todaysWeatherEvents.Count} weather events for day {dayNumber}");
    }

    /// <summary>
    ///     Selects weather from group with weights (weighted random).
    /// </summary>
    private ProtoId<CFWeatherPrototype> SelectWeatherWithWeights(List<CFWeatherTypeWeight> weatherPool, int totalWeight, Random rng)
    {
        // Optimization: use cached TotalWeight instead of Sum()
        var randomValue = rng.Next(totalWeight);

        var cumulativeWeight = 0;
        foreach (var weatherType in weatherPool)
        {
            cumulativeWeight += weatherType.Weight;
            if (randomValue < cumulativeWeight)
            {
                return weatherType.Id;
            }
        }

        // Fallback (should not happen)
        return weatherPool[0].Id;
    }

    /// <summary>
    ///     Updates weather state based on scheduled events.
    ///     Similar to UpdateCloudState().
    /// </summary>
    private void UpdateWeatherState(long currentDay, float normalizedTime)
    {
        if (_controller == null || _biome == null || _controllerUid == null)
            return;

        // Generate new events when day changes
        if (currentDay != _controller.CurrentDay)
        {
            GenerateWeatherEventsForDay(currentDay);
        }

        // Find current active event
        var activeEventIndex = -1;
        for (var i = 0; i < _todaysWeatherEvents.Count; i++)
        {
            var evt = _todaysWeatherEvents[i];
            if (normalizedTime >= evt.StartTime && normalizedTime < evt.EndTime)
            {
                activeEventIndex = i;
                break;
            }
        }

        var shouldBeActive = activeEventIndex != -1;

        // Event change
        if (activeEventIndex != _currentWeatherEventIndex)
        {
            _currentWeatherEventIndex = activeEventIndex;

            if (shouldBeActive)
            {
                var evt = _todaysWeatherEvents[activeEventIndex];

                // Load CFWeatherPrototype
                if (_proto.TryIndex(evt.WeatherProtoId, out var cfWeatherProto))
                {
                    _currentBaseWeatherProto = cfWeatherProto.BaseWeather;
                    _currentWeatherName = Loc.GetString(cfWeatherProto.Name);
                    _currentWeatherDescription = Loc.GetString(cfWeatherProto.Description);
                    // Optimization: don't create new list, use readonly list from prototype
                    _currentWeatherEffects = cfWeatherProto.Effects;
                    _weatherActive = _currentBaseWeatherProto != null;

                    Log.Info($"Weather started: {_currentWeatherName}");
                }
            }
            else
            {
                // Weather ended, switch to clear weather
                _currentBaseWeatherProto = null;
                _currentWeatherName = _clearWeatherName;
                _currentWeatherDescription = _clearWeatherDescription;
                _currentWeatherEffects = Array.Empty<string>();
                _weatherActive = false;

                Log.Debug("Weather ended -> clear");
            }
        }
        else if (!shouldBeActive && string.IsNullOrEmpty(_currentWeatherName))
        {
            // New day without events: set clear weather for state readability
            _currentBaseWeatherProto = null;
            _currentWeatherName = _clearWeatherName;
            _currentWeatherDescription = _clearWeatherDescription;
            _currentWeatherEffects = Array.Empty<string>();
            _weatherActive = false;
        }

        // Sync state to component
        var dirty = false;

        if (_controller.CurrentBaseWeatherProto != _currentBaseWeatherProto)
        {
            _controller.CurrentBaseWeatherProto = _currentBaseWeatherProto;
            dirty = true;
        }

        if (_controller.CurrentWeatherName != _currentWeatherName)
        {
            _controller.CurrentWeatherName = _currentWeatherName;
            dirty = true;
        }

        if (_controller.CurrentWeatherDescription != _currentWeatherDescription)
        {
            _controller.CurrentWeatherDescription = _currentWeatherDescription;
            dirty = true;
        }

        if (_controller.WeatherActive != _weatherActive)
        {
            _controller.WeatherActive = _weatherActive;
            dirty = true;
        }

        if (!WeatherEffectsEqual(_currentWeatherEffects, _controller.CurrentWeatherEffects))
        {
            _controller.CurrentWeatherEffects.Clear();
            _controller.CurrentWeatherEffects.AddRange(_currentWeatherEffects);
            dirty = true;
        }

        if (dirty)
            Dirty(_controllerUid.Value, _controller);
    }

    private static bool WeatherEffectsEqual(IReadOnlyList<string> desired, List<string> current)
    {
        return desired.Count == current.Count && desired.SequenceEqual(current);
    }

    private static CFDayPhase GetPhase(int hour, int minute)
    {
        var totalMinutes = hour * 60 + minute;
        if (totalMinutes < 4 * 60)
            return CFDayPhase.DeepNight;
        if (totalMinutes < 6 * 60)
            return CFDayPhase.Night;
        if (totalMinutes < 7 * 60)
            return CFDayPhase.Dawn;
        if (totalMinutes < 12 * 60)
            return CFDayPhase.Morning;
        if (totalMinutes < 17 * 60)
            return CFDayPhase.Day;
        if (totalMinutes < 19 * 60)
            return CFDayPhase.Afternoon;
        if (totalMinutes < 21 * 60)
            return CFDayPhase.Evening;
        if (totalMinutes < 23 * 60)
            return CFDayPhase.LateEvening;
        return CFDayPhase.DeepNight;
    }

    private static int MakeSeed(int roundSeed, long dayNumber, SeedCategory category)
    {
        unchecked
        {
            var s = roundSeed;
            s = (s * 397) ^ ((int)dayNumber);
            s = (s * 397) ^ (int)category;
            return s;
        }
    }
}
