using Content.Shared._Forge.Mount.Components;
using Content.Shared.Buckle;
using Content.Shared.Buckle.Components;
using Content.Shared.Damage;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.NPC;
using Content.Shared.Projectiles;
using Content.Shared.Standing;
using Content.Shared.Stunnable;

namespace Content.Shared._Forge.Mount;

/// <summary>
///     System managing mount/rider interactions via the RMC-14 buckle system.
///     Handles movement input relay, speed changes, and death handling.
///     IMPORTANT: Requires RMCAllowStrapMovementComponent on strap for buckled entities to move
/// </summary>
public sealed class CFSharedMountSystem : EntitySystem
{
    [Dependency] private readonly MobStateSystem _mobState = null!;
    [Dependency] private readonly SharedBuckleSystem _buckle = null!;
    [Dependency] private readonly SharedMoverController _mover = null!;
    [Dependency] private readonly MovementSpeedModifierSystem _movement = null!;
    [Dependency] private readonly StandingStateSystem _standing = null!;

    private EntityQuery<CFMountableComponent> _mountableQuery;

    public override void Initialize()
    {
        base.Initialize();

        _mountableQuery = GetEntityQuery<CFMountableComponent>();

        SubscribeLocalEvent<CFRiderComponent, MobStateChangedEvent>(OnRiderMobStateChanged);
        SubscribeLocalEvent<CFRiderComponent, StunnedEvent>(OnRiderStunned);
        SubscribeLocalEvent<CFRiderComponent, KnockedDownEvent>(OnRiderKnockedDown);
        SubscribeLocalEvent<CFMountableComponent, DownAttemptEvent>(OnDownAttempt);
        SubscribeLocalEvent<CFMountableComponent, StrappedEvent>(OnStrapped);
        SubscribeLocalEvent<CFMountableComponent, UnstrappedEvent>(OnUnstrapped);
        SubscribeLocalEvent<CFMountableComponent, MobStateChangedEvent>(OnMountMobStateChanged);
        SubscribeLocalEvent<CFMountableComponent, BeforeDamageChangedEvent>(OnMountBeforeDamageChanged);
        SubscribeLocalEvent<CFMountableComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshSpeed);
        SubscribeLocalEvent<ProjectileComponent, ProjectileHitEvent>(OnProjectileHitMount);

    }

    private void OnDownAttempt(Entity<CFMountableComponent> ent, ref DownAttemptEvent args)
    {
        if (ent.Comp.Rider != null)
            args.Cancel();
    }

    private void OnMountBeforeDamageChanged(Entity<CFMountableComponent> ent, ref BeforeDamageChangedEvent args)
    {
        if (args.Origin == ent.Comp.Rider)
            args.Cancelled = true;
    }

    private void OnRefreshSpeed(Entity<CFMountableComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        if (ent.Comp.Rider != null)
        {
            args.ModifySpeed(ent.Comp.MountedSpeed, ent.Comp.MountedSpeed);
        }
    }

    private void OnStrapped(Entity<CFMountableComponent> ent, ref StrappedEvent args)
    {
        if (_mobState.IsDead(ent))
        {
            _buckle.TryUnbuckle(args.Buckle.Owner, user: args.Buckle.Owner);
            RemCompDeferred<ActiveNPCComponent>(ent);
            return;
        }

        EnsureComp<InputMoverComponent>(ent);

        var rider = EnsureComp<CFRiderComponent>(args.Buckle.Owner);
        rider.Mount = ent.Owner;
        ent.Comp.Rider = args.Buckle.Owner;

        Dirty(ent.Owner, ent.Comp);
        Dirty(args.Buckle.Owner, rider);

        if (ent.Comp.ControlMovement)
        {
            _mover.SetRelay(args.Buckle.Owner, ent.Owner);
        }

        if (_standing.IsDown(ent))
            _standing.Stand(ent);

        RemCompDeferred<ActiveNPCComponent>(ent);

        _movement.RefreshMovementSpeedModifiers(ent);
    }

    private void OnProjectileHitMount(Entity<ProjectileComponent> projectile, ref ProjectileHitEvent args)
    {
        // Check shooter first - cheaper than component lookup
        if (args.Shooter == null)
            return;

        if (!_mountableQuery.TryComp(args.Target, out var mountable))
            return;

        if (mountable.Rider == args.Shooter)
            args.Handled = true;
    }

    private void OnUnstrapped(Entity<CFMountableComponent> ent, ref UnstrappedEvent args)
    {
        if (!TerminatingOrDeleted(args.Buckle.Owner))
        {
            RemCompDeferred<RelayInputMoverComponent>(args.Buckle.Owner);
            RemCompDeferred<CFRiderComponent>(args.Buckle.Owner);
        }

        ent.Comp.Rider = null;
        Dirty(ent.Owner, ent.Comp);

        if (!TerminatingOrDeleted(ent) && !_mobState.IsDead(ent))
            EnsureComp<ActiveNPCComponent>(ent);

        _movement.RefreshMovementSpeedModifiers(ent);
    }

    private void OnRiderMobStateChanged(Entity<CFRiderComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Alive || ent.Comp.Mount == null)
            return;

        var mount = ent.Comp.Mount.Value;

        if (!TerminatingOrDeleted(mount) && !_mobState.IsDead(mount))
            EnsureComp<ActiveNPCComponent>(mount);

        RemCompDeferred<RelayInputMoverComponent>(ent.Owner);

        if (args.NewMobState == MobState.Dead)
            _buckle.TryUnbuckle(ent.Owner, user: null);
    }

    private void OnRiderStunned(Entity<CFRiderComponent> ent, ref StunnedEvent args)
    {
        DisableRiderControl(ent);
    }

    private void OnRiderKnockedDown(Entity<CFRiderComponent> ent, ref KnockedDownEvent args)
    {
        DisableRiderControl(ent);
    }

    private void DisableRiderControl(Entity<CFRiderComponent> ent)
    {
        if (ent.Comp.Mount is not { } mount)
            return;

        if (!TerminatingOrDeleted(mount) && !_mobState.IsDead(mount))
            EnsureComp<ActiveNPCComponent>(mount);

        RemCompDeferred<RelayInputMoverComponent>(ent.Owner);
    }

    private void OnMountMobStateChanged(Entity<CFMountableComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Alive)
        {
            ent.Comp.ControlMovement = false;
            Dirty(ent.Owner, ent.Comp);

            _buckle.StrapSetEnabled(ent, false);
        }
        else
        {
            ent.Comp.ControlMovement = true;
            Dirty(ent.Owner, ent.Comp);

            _buckle.StrapSetEnabled(ent, true);
        }
    }
}
