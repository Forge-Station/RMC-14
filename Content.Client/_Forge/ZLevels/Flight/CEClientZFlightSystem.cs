using System.Numerics;
using Content.Client._Forge.ZLevels.Core;
using Content.Shared._Forge.ZLevels.Core.Components;
using Content.Shared._Forge.ZLevels.Flight;
using Content.Shared._Forge.ZLevels.Flight.Components;
using Robust.Client.GameObjects;
using Robust.Shared.Timing;

namespace Content.Client._Forge.ZLevels.Flight;

public sealed class CEClientZFlightSystem : CESharedZFlightSystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly SpriteSystem _sprite = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<CEZFlyerComponent, CEZPhysicsComponent, TransformComponent, SpriteComponent>();
        while (query.MoveNext(out var uid, out var flyer, out var zPhys, out var xform, out var sprite))
        {
            if (!flyer.Active)
                continue;
            if (_timing.CurTime < flyer.NextVfx)
                continue;
            flyer.NextVfx = _timing.CurTime + TimeSpan.FromSeconds(0.2f);

            var vfx = SpawnAtPosition(flyer.FlightVfx, xform.Coordinates);

            _sprite.SetOffset((vfx, sprite), new Vector2(0, zPhys.LocalPosition * CEClientZLevelsSystem.ZLevelOffset) + zPhys.SpriteOffsetDefault);
        }
    }
}
