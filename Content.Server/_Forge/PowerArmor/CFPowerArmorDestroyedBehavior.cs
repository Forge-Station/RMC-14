using Content.Server.Destructible;
using Content.Server.Destructible.Thresholds.Behaviors;
using Content.Shared._Forge.PowerArmor;

namespace Content.Server._Forge.PowerArmor;

/// <summary>
///     Custom destruction behavior for Power Armor.
///     Instead of deleting the entity, marks it as broken and ejects the pilot.
/// </summary>
[DataDefinition]
public sealed partial class CFPowerArmorDestroyedBehavior : IThresholdBehavior
{
    public void Execute(EntityUid owner, DestructibleSystem system, EntityUid? cause = null)
    {
        var entityManager = system.EntityManager;

        if (!entityManager.TryGetComponent<CFPowerArmorComponent>(owner, out var armor))
            return;

        // Already broken - nothing to do
        if (armor.IsBroken)
            return;

        // Use the system to mark as broken (handles access permissions)
        var powerArmorSystem = entityManager.System<CFPowerArmorSystem>();
        powerArmorSystem.MarkBroken((owner, armor));
    }
}
