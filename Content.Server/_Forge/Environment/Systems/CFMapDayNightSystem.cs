using Content.Server.GameTicking;
using Content.Shared._Forge.Environment;
using Content.Shared._Forge.Environment.Components;
using Robust.Shared.Prototypes;
using Content.Shared.GameTicking;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Robust.Shared.Timing;
using Robust.Shared.GameObjects;
using Robust.Shared.Map.Components;

namespace Content.Server._Forge.Environment.Systems;

/// <summary>
///     Distributor system that copies time data from CFRoundEnvironmentComponent
///     to all maps with CFMapDayNightComponent.
/// </summary>
public sealed class CFMapDayNightSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly GameTicker _ticker = default!;
    [Dependency] private readonly SharedLightCycleSystem _lightCycle = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;

    private TimeSpan _nextUpdate;

    public override void Initialize()
    {
        base.Initialize();

        // Ensure CFRoundEnvironmentSystem updates before us
        UpdatesAfter.Add(typeof(CFRoundEnvironmentSystem));

        SubscribeLocalEvent<CFMapDayNightComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<CFMapDayNightComponent, ComponentRemove>(OnComponentRemove);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    private void OnRoundRestart(RoundRestartCleanupEvent ev)
    {
        _nextUpdate = TimeSpan.Zero;
    }

    private void OnMapInit(EntityUid owner, CFMapDayNightComponent ent, MapInitEvent args)
    {
        if (ent.EnableLightCycle)
        {
            ApplyLightCycle((owner, ent));

            // If a controller already exists, immediately sync light cycle to current time.
            var controllerQuery = EntityQueryEnumerator<CFRoundEnvironmentComponent>();
            if (controllerQuery.MoveNext(out _, out var controller))
            {
                var target = GetTargetMap(owner);
                if (target is EntityUid targetMapUid)
                {
                    SyncLightCycle(targetMapUid, ent, controller, _timing.CurTime);
                }
            }
        }
    }

    private void OnComponentRemove(EntityUid owner, CFMapDayNightComponent ent, ComponentRemove args)
    {
        var target = GetTargetMap(owner);
        if (target is not EntityUid mapUid)
            return;

        RemComp<LightCycleComponent>(mapUid);
    }

    private void ApplyLightCycle(Entity<CFMapDayNightComponent> ent)
    {
        var target = GetTargetMap(ent.Owner);
        if (target is not EntityUid mapUid)
            return;

        var lightCycle = EnsureComp<LightCycleComponent>(mapUid);
        lightCycle.Enabled = true;
        lightCycle.InitialOffset = false;
        lightCycle.UsePiecewiseLightCycle = true; // Forge: Use realistic light cycle with extended daylight

        var mapLight = EnsureComp<MapLightComponent>(mapUid);

        if (mapLight.AmbientLightColor == default || mapLight.AmbientLightColor == MapLightComponent.DefaultColor)
            mapLight.AmbientLightColor = Color.FromSrgb(Color.White);

        lightCycle.OriginalColor = mapLight.AmbientLightColor;

        // Get duration from global controller, fallback to 10 minutes if controller not yet initialized
        var controllerQuery = EntityQueryEnumerator<CFRoundEnvironmentComponent>();
        if (controllerQuery.MoveNext(out _, out var controller))
        {
            lightCycle.Duration = TimeSpan.FromMinutes(controller.CycleDurationMinutes);
        }
        else
        {
            lightCycle.Duration = TimeSpan.FromMinutes(10); // Fallback, will be updated when controller initializes
        }

        Dirty(mapUid, lightCycle);
        Dirty(mapUid, mapLight);
    }

    private EntityUid? GetTargetMap(EntityUid owner)
    {
        if (HasComp<MapComponent>(owner))
            return owner;

        if (!TryComp(owner, out TransformComponent? xform) || xform.MapUid is not { } mapUid)
            return null;

        return mapUid;
    }

    private void SyncLightCycle(EntityUid mapUid, CFMapDayNightComponent mapComp, CFRoundEnvironmentComponent controller, TimeSpan curTime)
    {
        if (!mapComp.EnableLightCycle)
            return;

        if (!TryComp<LightCycleComponent>(mapUid, out var lightCycle))
            return;

        // Apply biome-specific light settings
        if (!_proto.TryIndex(controller.Biome, out BiomePrototype? biome))
        {
             if (!_proto.TryIndex("Temperate", out biome))
                 return;
        }

        lightCycle.MinLightLevel = biome.LightMinLevel;
        lightCycle.MaxLightLevel = biome.LightMaxLevel;
        lightCycle.ClipLight = biome.LightClipLevel;
        if (TryComp(mapUid, out MapLightComponent? mapLight))
        {
            mapLight.AmbientLightColor = biome.LightOriginalColor;
            Dirty(mapUid, mapLight);
        }
        Dirty(mapUid, lightCycle);

        // Sync light cycle duration with global controller (includes jitter)
        var targetDuration = TimeSpan.FromMinutes(controller.CycleDurationMinutes);
        if (lightCycle.Duration != targetDuration)
        {
            lightCycle.Duration = targetDuration;
            Dirty(mapUid, lightCycle);
        }

        // Sync light cycle offset with normalized time so that current phase matches controller time.
        var elapsed = curTime - _ticker.RoundStartTimeSpan;
        var desiredPhaseSeconds = controller.NormalizedTime * lightCycle.Duration.TotalSeconds;
        var offset = TimeSpan.FromSeconds(desiredPhaseSeconds) - elapsed;
        _lightCycle.SetOffset((mapUid, lightCycle), offset);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // Throttle updates to once per second
        var curTime = _timing.CurTime;
        if (curTime < _nextUpdate)
            return;

        _nextUpdate = curTime + TimeSpan.FromSeconds(1.0);

        // Find global environment controller
        var controllerQuery = EntityQueryEnumerator<CFRoundEnvironmentComponent>();
        if (!controllerQuery.MoveNext(out var controllerUid, out var controller))
            return; // No global controller, nothing to distribute

        // Copy time data to all maps with CFMapDayNightComponent
        var mapQuery = EntityQueryEnumerator<CFMapDayNightComponent>();
        while (mapQuery.MoveNext(out var mapUid, out var mapComp))
        {
            var dirty = false;

            if (mapComp.Hour != controller.CurrentHour)
            {
                mapComp.Hour = controller.CurrentHour;
                dirty = true;
            }

            if (mapComp.Minute != controller.CurrentMinute)
            {
                mapComp.Minute = controller.CurrentMinute;
                dirty = true;
            }

            if (mapComp.NormalizedTime != controller.NormalizedTime)
            {
                mapComp.NormalizedTime = controller.NormalizedTime;
                dirty = true;
            }

            if (mapComp.Phase != controller.CurrentPhase)
            {
                mapComp.Phase = controller.CurrentPhase;
                dirty = true;
            }

            if (mapComp.DayNumber != controller.CurrentDay)
            {
                mapComp.DayNumber = controller.CurrentDay;
                dirty = true;
            }

            if (dirty)
            {
                Dirty(mapUid, mapComp);
            }

            // Update light cycle duration/offset if enabled
            var target = GetTargetMap(mapUid);
            if (target is EntityUid targetMapUid)
                SyncLightCycle(targetMapUid, mapComp, controller, curTime);
        }
    }
}
