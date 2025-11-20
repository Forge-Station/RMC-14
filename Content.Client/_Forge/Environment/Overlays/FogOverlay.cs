using System.Numerics;
using Content.Client.Parallax;
using Content.Shared._Forge.Environment.Components;
using Content.Shared.Light.Components;
using Content.Shared.Weather;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Client._Forge.Environment.Overlays;

public sealed class FogOverlay : Overlay
{
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly IEntityManager _entManager = default!;
    [Dependency] private readonly IMapManager _mapManager = default!;
    [Dependency] private readonly IClyde _clyde = default!;
    [Dependency] private readonly IGameTiming _timing = default!;

    private readonly SharedTransformSystem _transform;
    private readonly SharedWeatherSystem _weather;
    private readonly ParallaxSystem _parallax;
    private readonly SharedMapSystem _mapSystem;
    private readonly SpriteSystem _spriteSystem;

    public override OverlaySpace Space => OverlaySpace.WorldSpaceBelowFOV;

    private static readonly ResPath NoiseTexturePath = new("/Textures/Parallaxes/noise.png");
    private readonly SpriteSpecifier.Texture _noiseTexture;
    
    private IRenderTexture? _blep;
    private List<Entity<MapGridComponent>> _grids = new();
    
    private static readonly ProtoId<ShaderPrototype> StencilMask = "StencilMask";
    private static readonly ProtoId<ShaderPrototype> StencilDraw = "StencilDraw";
    
    // Cached shader instances to avoid allocations every frame
    private readonly ShaderInstance _maskShader;
    private readonly ShaderInstance _drawShader;

    public FogOverlay()
    {
        IoCManager.InjectDependencies(this);
        
        _transform = _entManager.System<SharedTransformSystem>();
        _weather = _entManager.System<SharedWeatherSystem>();
        _parallax = _entManager.System<ParallaxSystem>();
        _mapSystem = _entManager.System<SharedMapSystem>();
        _spriteSystem = _entManager.System<SpriteSystem>();
        
        _noiseTexture = new SpriteSpecifier.Texture(NoiseTexturePath);
        
        // Cache shader instances to eliminate per-frame allocations
        _maskShader = _proto.Index(StencilMask).InstanceUnique();
        _drawShader = _proto.Index(StencilDraw).InstanceUnique();
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        var mapUid = _mapSystem.GetMap(args.MapId);
        if (!_entManager.TryGetComponent(mapUid, out CFMapFogComponent? fog) || 
            !fog.FogActive || 
            fog.FogOpacity <= 0f)
            return;

        var worldHandle = args.WorldHandle;
        var worldBounds = args.WorldBounds;
        
        // Capture values for lambda to avoid CS1628
        var mapId = args.MapId;
        var worldAABB = args.WorldAABB;
        var viewportSize = args.Viewport.Size;
        var invMatrix = args.Viewport.GetWorldToLocalMatrix();

        // 1. Prepare Stencil Mask (Draw white rects where fog should be BLOCKED)
        if (_blep == null || _blep.Texture.Size != viewportSize)
        {
            _blep?.Dispose();
            _blep = _clyde.CreateRenderTarget(viewportSize, new RenderTargetFormatParameters(RenderTargetColorFormat.Rgba8Srgb));
        }

        worldHandle.RenderInRenderTarget(_blep, () =>
        {
            var xformQuery = _entManager.GetEntityQuery<TransformComponent>();
            _grids.Clear();
            _mapManager.FindGridsIntersecting(mapId, worldAABB, ref _grids);

            foreach (var grid in _grids)
            {
                var matrix = _transform.GetWorldMatrix(grid, xformQuery);
                // Transform grid coordinates to screen space (RenderInRenderTarget resets to Identity)
                var matty = Matrix3x2.Multiply(matrix, invMatrix);
                worldHandle.SetTransform(matty);

                _entManager.TryGetComponent(grid.Owner, out RoofComponent? roofComp);

                foreach (var tile in _mapSystem.GetTilesIntersecting(grid.Owner, grid, worldAABB))
                {
                    // Skip tiles where weather can affect (transparent = fog will render)
                    // Draw white on blocked tiles (mask them out)
                    if (_weather.CanWeatherAffect(grid.Owner, grid, tile, roofComp))
                    {
                        continue;
                    }

                    var gridTile = new Box2(tile.GridIndices * grid.Comp.TileSize,
                        (tile.GridIndices + Vector2i.One) * grid.Comp.TileSize);

                    worldHandle.DrawRect(gridTile, Color.White);
                }
            }
        }, Color.Transparent);

        // 2. Apply Stencil Mask
        worldHandle.SetTransform(Matrix3x2.Identity); // Reset to identity for screen-space mask drawing
        worldHandle.UseShader(_maskShader);
        worldHandle.DrawTextureRect(_blep.Texture, worldBounds); 
        
        // 3. Draw Fog (using StencilDraw shader to respect the mask)
        worldHandle.UseShader(_drawShader);
        
        var curTime = _timing.RealTime;
        var sprite = _spriteSystem.GetFrame(_noiseTexture, curTime);
        var position = args.Viewport.Eye?.Position.Position ?? Vector2.Zero;

        // Fog Color & Opacity
        var color = fog.FogColor.WithAlpha(fog.FogOpacity);

        _parallax.DrawParallax(worldHandle, worldAABB, sprite, curTime, position, fog.FogDrift, modulate: color);

        // 4. Cleanup
        worldHandle.SetTransform(Matrix3x2.Identity);
        worldHandle.UseShader(null);
    }
    
    protected override void DisposeBehavior()
    {
        base.DisposeBehavior();
        
        _blep?.Dispose();
        _blep = null;
        
        _maskShader?.Dispose();
        _drawShader?.Dispose();
    }
}
