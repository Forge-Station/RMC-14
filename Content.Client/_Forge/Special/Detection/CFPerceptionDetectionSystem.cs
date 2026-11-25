using System.Numerics;
using Content.Shared._Forge.PowerArmor;
using Content.Shared._Forge.Special;
using Content.Shared._Forge.Special.Detection;
using Robust.Client.Animations;
using Robust.Client.GameObjects;
using Robust.Client.Player;
using Robust.Shared.Map;
using Robust.Shared.Physics;
using Robust.Shared.Timing;

namespace Content.Client._Forge.Special.Detection;

/// <summary>
/// Client-side system that controls visibility of CFPerceptionDetectable entities
/// based on the local player's Perception stat.
/// Uses Generic GetEntitiesInRange for optimized spatial queries.
/// </summary>
public sealed class CFPerceptionDetectionSystem : EntitySystem
{
    [Dependency] private readonly IPlayerManager _player = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly AnimationPlayerSystem _animation = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly SpriteSystem _sprite = default!;
    [Dependency] private readonly CFSharedSpecialSystem _special = default!;

    private const string AnimationKey = "cf-perception-fade";
    private const float AnimationLength = 0.3f;
    private const float VisibleAlpha = 1.0f;
    private const float HiddenAlpha = 0.0f;

    // Throttle updates for performance
    private int _frameCounter;
    private const int UpdateInterval = 4; // Every 4 frames (~15 Hz at 60 FPS)

    // Buffer distance for edge cases
    private const float RangeBuffer = 2f;

    // Track visible entities this frame
    private readonly HashSet<EntityUid> _visibleThisFrame = new();

    // Cached queries
    private EntityQuery<CFSpecialComponent> _specialQuery;
    private EntityQuery<CFPowerArmorComponent> _powerArmorQuery;
    private EntityQuery<TransformComponent> _xformQuery;
    private EntityQuery<SpriteComponent> _spriteQuery;
    private EntityQuery<CFPerceptionDetectableComponent> _detectableQuery;

    // Lookup flags for spatial query
    private const LookupFlags Flags = LookupFlags.Static | LookupFlags.Sundries | LookupFlags.Approximate | LookupFlags.Sensors;

    public override void Initialize()
    {
        base.Initialize();

        _specialQuery = GetEntityQuery<CFSpecialComponent>();
        _powerArmorQuery = GetEntityQuery<CFPowerArmorComponent>();
        _xformQuery = GetEntityQuery<TransformComponent>();
        _spriteQuery = GetEntityQuery<SpriteComponent>();
        _detectableQuery = GetEntityQuery<CFPerceptionDetectableComponent>();

        // Set initial visibility to hidden for detectable entities
        SubscribeLocalEvent<CFPerceptionDetectableComponent, ComponentStartup>(OnDetectableStartup);

        // Handle animation completion
        SubscribeLocalEvent<CFPerceptionRevealedComponent, AnimationCompletedEvent>(OnAnimationCompleted);
    }

    /// <summary>
    /// When a detectable entity spawns, hide it by default.
    /// Only players with sufficient Perception will see it.
    /// </summary>
    private void OnDetectableStartup(Entity<CFPerceptionDetectableComponent> entity, ref ComponentStartup args)
    {
        if (!_spriteQuery.TryGetComponent(entity, out var sprite))
            return;

        // Store original alpha and hide the entity
        entity.Comp.OriginalAlpha = sprite.Color.A;
        sprite.Visible = false;
    }

    /// <summary>
    /// When fade-out animation completes, hide the sprite.
    /// </summary>
    private void OnAnimationCompleted(Entity<CFPerceptionRevealedComponent> entity, ref AnimationCompletedEvent args)
    {
        if (args.Key != AnimationKey)
            return;

        // If entity is not in visible set, it means fade-out completed
        if (!_visibleThisFrame.Contains(entity.Owner))
        {
            if (_spriteQuery.TryGetComponent(entity, out var sprite))
            {
                sprite.Visible = false;
            }
            RemCompDeferred<CFPerceptionRevealedComponent>(entity);
        }
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (!_timing.IsFirstTimePredicted)
            return;

        // Throttle: update every N frames
        if (_frameCounter++ % UpdateInterval != 0)
            return;

        var localPlayer = _player.LocalEntity;
        if (localPlayer == null)
            return;

        // Check if local player has SPECIAL stats (or is Power Armor with pilot)
        if (!_specialQuery.HasComponent(localPlayer.Value) && !_powerArmorQuery.HasComponent(localPlayer.Value))
        {
            // Non-SPECIAL players see everything
            EnsureAllVisible();
            return;
        }

        // Get player position
        if (!_xformQuery.TryGetComponent(localPlayer.Value, out var playerXform))
            return;

        var playerPos = _transform.GetWorldPosition(playerXform);
        var playerMapId = playerXform.MapID;

        // Get detection range from Perception (uses GetStat which handles Power Armor)
        var perception = _special.GetStat(localPlayer.Value, CFSpecialStatType.Perception);
        var detectionRange = (float)perception;

        _visibleThisFrame.Clear();

        // GENERIC spatial query - filters by component INSIDE the broadphase!
        var detectableEntities = new HashSet<Entity<CFPerceptionDetectableComponent>>();
        _lookup.GetEntitiesInRange(
            playerMapId,
            playerPos,
            detectionRange + RangeBuffer,
            detectableEntities,
            Flags
        );

        // Process entities in range
        foreach (var (uid, detectable) in detectableEntities)
        {
            if (!_xformQuery.TryGetComponent(uid, out var entityXform))
                continue;

            var entityPos = _transform.GetWorldPosition(entityXform);
            var distance = Vector2.Distance(playerPos, entityPos);

            if (distance <= detectionRange)
            {
                // Entity is within detection range - should be visible
                EnsureComp<CFPerceptionRevealedComponent>(uid);
                _visibleThisFrame.Add(uid);
            }
        }

        // Process visibility changes for all revealed entities
        ProcessVisibilityChanges();
    }

    private void ProcessVisibilityChanges()
    {
        var query = AllEntityQuery<CFPerceptionRevealedComponent, CFPerceptionDetectableComponent, SpriteComponent>();
        while (query.MoveNext(out var uid, out _, out var detectable, out var sprite))
        {
            if (_visibleThisFrame.Contains(uid))
            {
                // Entity should be visible - fade in
                FadeIn(uid, detectable, sprite);
            }
            else
            {
                // Entity should be hidden - fade out
                FadeOut(uid, sprite);
            }
        }
    }

    private void FadeIn(EntityUid uid, CFPerceptionDetectableComponent detectable, SpriteComponent sprite)
    {
        // Make sprite visible first (was hidden)
        if (!sprite.Visible)
        {
            sprite.Visible = true;
            // Start from alpha 0 for smooth fade-in
            _sprite.SetColor((uid, sprite), sprite.Color.WithAlpha(HiddenAlpha));
        }

        // Already fully visible or animation running
        if (sprite.Color.A >= detectable.OriginalAlpha || _animation.HasRunningAnimation(uid, AnimationKey))
            return;

        _animation.Play(uid, new Animation()
        {
            Length = TimeSpan.FromSeconds(AnimationLength),
            AnimationTracks =
            {
                new AnimationTrackComponentProperty()
                {
                    ComponentType = typeof(SpriteComponent),
                    Property = nameof(SpriteComponent.Color),
                    KeyFrames =
                    {
                        new AnimationTrackProperty.KeyFrame(sprite.Color, 0f),
                        new AnimationTrackProperty.KeyFrame(sprite.Color.WithAlpha(detectable.OriginalAlpha), AnimationLength)
                    }
                }
            }
        }, AnimationKey);
    }

    private void FadeOut(EntityUid uid, SpriteComponent sprite)
    {
        // Animation running - don't interrupt
        if (_animation.HasRunningAnimation(uid, AnimationKey))
            return;

        // Already fully hidden - handled by OnAnimationCompleted
        if (sprite.Color.A <= HiddenAlpha)
        {
            sprite.Visible = false;
            RemCompDeferred<CFPerceptionRevealedComponent>(uid);
            return;
        }

        _animation.Play(uid, new Animation()
        {
            Length = TimeSpan.FromSeconds(AnimationLength),
            AnimationTracks =
            {
                new AnimationTrackComponentProperty()
                {
                    ComponentType = typeof(SpriteComponent),
                    Property = nameof(SpriteComponent.Color),
                    KeyFrames =
                    {
                        new AnimationTrackProperty.KeyFrame(sprite.Color, 0f),
                        new AnimationTrackProperty.KeyFrame(sprite.Color.WithAlpha(HiddenAlpha), AnimationLength)
                    }
                }
            }
        }, AnimationKey);
    }

    private void EnsureAllVisible()
    {
        // For non-SPECIAL players: ensure all detectable entities are visible
        var query = AllEntityQuery<CFPerceptionDetectableComponent, SpriteComponent>();
        while (query.MoveNext(out var uid, out var detectable, out var sprite))
        {
            // Make visible with original alpha
            sprite.Visible = true;
            _sprite.SetColor((uid, sprite), sprite.Color.WithAlpha(detectable.OriginalAlpha));

            // Remove tracking component if present
            RemCompDeferred<CFPerceptionRevealedComponent>(uid);
        }
    }
}
