using System.Collections.Generic;
using System.Numerics;
using Content.Shared._Forge.Environment.Components;
using Content.Shared.Light.Components;
using Robust.Client.Graphics;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Utility;

namespace Content.Client.Overlays;

public sealed partial class StencilOverlay
{
    private readonly Dictionary<ResPath, SpriteSpecifier.Texture> _cloudTextureCache = new();

    private void DrawCloudLayer(in OverlayDrawArgs args, CFMapCloudComponent component, Matrix3x2 invMatrix)
    {
        if (!component.CloudsActive || component.CloudOpacity <= 0f)
            return;

        var worldHandle = args.WorldHandle;
        var mapId = args.MapId;
        var worldAABB = args.WorldAABB;
        var worldBounds = args.WorldBounds;
        var eyePosition = args.Viewport.Eye?.Position.Position ?? Vector2.Zero;

        worldHandle.RenderInRenderTarget(_blep!, () =>
        {
            var xformQuery = _entManager.GetEntityQuery<TransformComponent>();
            _grids.Clear();
            _mapManager.FindGridsIntersecting(mapId, worldAABB, ref _grids);

            foreach (var grid in _grids)
            {
                var worldMatrix = _transform.GetWorldMatrix(grid, xformQuery) * invMatrix;
                worldHandle.SetTransform(worldMatrix);
                _entManager.TryGetComponent(grid.Owner, out RoofComponent? roofComp);

                foreach (var tile in _map.GetTilesIntersecting(grid.Owner, grid, worldAABB))
                {
                    if (component.RespectWeatherBlockers && _weather.CanWeatherAffect(grid.Owner, grid, tile, roofComp))
                        continue;

                    var tileBox = new Box2(tile.GridIndices * grid.Comp.TileSize,
                        (tile.GridIndices + Vector2i.One) * grid.Comp.TileSize);
                    worldHandle.DrawRect(tileBox, Color.White);
                }
            }
        }, Color.Transparent);

        worldHandle.SetTransform(Matrix3x2.Identity);
        if (!_protoManager.TryIndex<ShaderPrototype>(component.MaskShaderPrototype, out var maskPrototype))
            return;

        var maskShader = maskPrototype.Instance();
        worldHandle.UseShader(maskShader);
        worldHandle.DrawTextureRect(_blep!.Texture, worldBounds);

        var curTime = _timing.RealTime;
        
        if (!_cloudTextureCache.TryGetValue(component.TexturePath, out var textureSpec))
        {
            textureSpec = new SpriteSpecifier.Texture(component.TexturePath);
            _cloudTextureCache[component.TexturePath] = textureSpec;
        }
        
        var sprite = _sprite.GetFrame(textureSpec, curTime);

        if (!_protoManager.TryIndex<ShaderPrototype>(component.DrawShaderPrototype, out var drawPrototype))
            return;

        var drawShader = drawPrototype.Instance();
        worldHandle.UseShader(drawShader);
        var alpha = MathHelper.Clamp(component.Opacity * component.CloudOpacity, 0f, 1f);
        var modulate = component.Tint.WithAlpha(alpha);
        _parallax.DrawParallax(worldHandle, worldAABB, sprite, curTime, eyePosition, component.CloudDrift,
            scale: component.Scale, modulate: modulate);

        worldHandle.SetTransform(Matrix3x2.Identity);
        worldHandle.UseShader(null);
    }
}
