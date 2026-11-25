using Content.Shared.Damage;

namespace Content.Shared.Throwing
{
    /// <summary>
    ///     Base class for all throw events.
    /// </summary>
    public abstract class ThrowEvent : HandledEntityEventArgs
    {
        public readonly EntityUid Thrown;
        public readonly EntityUid Target;
        public ThrownItemComponent Component;

        public ThrowEvent(EntityUid thrown, EntityUid target, ThrownItemComponent component)
        {
            Thrown = thrown;
            Target = target;
            Component = component;
        }
    }

    /// <summary>
    ///     Raised directed on the target entity being hit by the thrown entity.
    /// </summary>
    public sealed class ThrowHitByEvent : ThrowEvent
    {
        public ThrowHitByEvent(EntityUid thrown, EntityUid target, ThrownItemComponent component) : base(thrown, target, component)
        {
        }
    }

    /// <summary>
    ///     Raised directed on the thrown entity that hits another.
    /// </summary>
    public sealed class ThrowDoHitEvent : ThrowEvent
    {
        public ThrowDoHitEvent(EntityUid thrown, EntityUid target, ThrownItemComponent component) : base(thrown, target, component)
        {
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // FORGE: Thrown damage modifier event
    // Allows systems to modify thrown item damage before it's applied.
    // Used by: Content.Shared/_Forge/Special/Modifiers/CFStrengthModifierSystem.cs
    // ═══════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     Raised on thrown item to allow modifying damage before applying.
    ///     Thrower field contains the entity who threw (for stat lookups).
    /// </summary>
    [ByRefEvent]
    public record struct GetThrownDamageEvent(EntityUid Thrown, DamageSpecifier Damage, EntityUid? Thrower);
    // ═══════════════════════════════════════════════════════════════════════════
}
