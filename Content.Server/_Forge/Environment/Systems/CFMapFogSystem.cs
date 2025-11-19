using Content.Shared._Forge.Environment.Components;
using Content.Shared.GameTicking;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Environment.Systems;

/// <summary>
///     Distributor system that copies fog data from CFRoundEnvironmentComponent
///     to all maps with CFMapFogComponent.
/// </summary>
public sealed class CFMapFogSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;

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

        // Copy fog data to all maps with CFMapFogComponent
        var mapQuery = EntityQueryEnumerator<CFMapFogComponent>();
        while (mapQuery.MoveNext(out var mapUid, out var mapComp))
        {
            var dirty = false;

            if (mapComp.FogActive != controller.FogActive)
            {
                mapComp.FogActive = controller.FogActive;
                dirty = true;
            }

            if (!MathHelper.CloseTo(mapComp.FogOpacity, controller.FogOpacity))
            {
                mapComp.FogOpacity = controller.FogOpacity;
                dirty = true;
            }

            if (mapComp.FogColor != controller.FogColor)
            {
                mapComp.FogColor = controller.FogColor;
                dirty = true;
            }

            if (mapComp.FogDrift != controller.FogDrift)
            {
                mapComp.FogDrift = controller.FogDrift;
                dirty = true;
            }

            if (dirty)
            {
                Dirty(mapUid, mapComp);
            }
        }
    }
}
