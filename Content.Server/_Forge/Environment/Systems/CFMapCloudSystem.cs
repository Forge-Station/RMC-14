using Content.Shared._Forge.Environment.Components;
using Content.Shared.GameTicking;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Environment.Systems;

/// <summary>
///     Distributor system that copies cloud data from CFRoundEnvironmentComponent
///     to all maps with CFMapCloudComponent.
/// </summary>
public sealed class CFMapCloudSystem : EntitySystem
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

        // Copy cloud data to all maps with CFMapCloudComponent
        var mapQuery = EntityQueryEnumerator<CFMapCloudComponent>();
        while (mapQuery.MoveNext(out var mapUid, out var mapComp))
        {
            var dirty = false;

            if (mapComp.CloudsActive != controller.CloudsActive)
            {
                mapComp.CloudsActive = controller.CloudsActive;
                dirty = true;
            }

            if (!MathHelper.CloseTo(mapComp.CloudOpacity, controller.CloudOpacity))
            {
                mapComp.CloudOpacity = controller.CloudOpacity;
                dirty = true;
            }

            if (mapComp.CloudDrift != controller.CloudDrift)
            {
                mapComp.CloudDrift = controller.CloudDrift;
                dirty = true;
            }

            if (dirty)
            {
                Dirty(mapUid, mapComp);
            }
        }
    }
}
