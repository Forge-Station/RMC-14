using Content.Server.Atmos.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Shared._Forge.Environment.Components;
using Content.Shared.GameTicking;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Environment.Systems;

/// <summary>
///     Distributor system that copies temperature data from CFRoundEnvironmentComponent
///     to all maps with CFMapTemperatureComponent.
/// </summary>
public sealed class CFMapTemperatureSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly AtmosphereSystem _atmosphere = default!;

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

        // Find global environment controller
        var controllerQuery = EntityQueryEnumerator<CFRoundEnvironmentComponent>();
        if (!controllerQuery.MoveNext(out var controllerUid, out var controller))
            return; // No global controller, nothing to distribute

        // Copy temperature data to all maps with CFMapTemperatureComponent
        var mapQuery = EntityQueryEnumerator<CFMapTemperatureComponent>();
        while (mapQuery.MoveNext(out var mapUid, out var mapComp))
        {
            var dirty = false;

            if (mapComp.CurrentTemperature != controller.CurrentTemperature)
            {
                mapComp.CurrentTemperature = controller.CurrentTemperature;
                dirty = true;
            }

            if (dirty)
            {
                Dirty(mapUid, mapComp);
            }

            // Push temperature directly into map atmosphere if present
            if (TryComp(mapUid, out MapAtmosphereComponent? mapAtmos) && !mapAtmos.Space)
            {
                mapAtmos.Mixture.SetMapTemperature(controller.CurrentTemperature);
                _atmosphere.SetMapGasMixture(mapUid, mapAtmos.Mixture, mapAtmos, updateTiles: false);
            }

            // TODO: Apply temperature effects to entities on this map
        }
    }
}
