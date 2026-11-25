using System.Linq;
using Content.Server.Storage.Components;
using Content.Server.Storage.EntitySystems;
using Content.Shared._Forge.Special;
using Content.Shared._Forge.Special.Modifiers;
using Content.Shared._Forge.Storage;
using Content.Shared.Body.Components;
using Content.Shared.Damage;
using Content.Shared.Destructible;
using Content.Shared.Popups;
using Robust.Shared.Containers;
using Robust.Shared.Random;

namespace Content.Server._Forge.Storage;

/// <summary>
///     Server-side concrete implementation of the SPECIAL-based lock system.
///     Handles destruction events - when locked crate is smashed, some items are destroyed based on Luck.
/// </summary>
public sealed class CFSpecialLockSystem : Shared._Forge.Storage.CFSpecialLockSystem
{
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly CFSharedSpecialSystem _special = default!;
    [Dependency] private readonly SharedContainerSystem _container = default!;

    private const string TrashPrototype = "CFCrateTrash";

    public override void Initialize()
    {
        base.Initialize();

        // Track last attacker for Luck calculation on destruction
        SubscribeLocalEvent<CFSpecialLockComponent, DamageChangedEvent>(OnDamageChanged);

        // Handle destruction - destroy items when locked crate is smashed
        // MUST run before EntityStorageSystem which empties the container
        SubscribeLocalEvent<CFSpecialLockComponent, DestructionEventArgs>(OnDestruction,
            before: new[] { typeof(EntityStorageSystem) });
    }

    private void OnDamageChanged(Entity<CFSpecialLockComponent> ent, ref DamageChangedEvent args)
    {
        if (args.DamageIncreased && args.Origin != null)
            ent.Comp.LastAttacker = args.Origin;
    }

    private void OnDestruction(Entity<CFSpecialLockComponent> ent, ref DestructionEventArgs args)
    {
        // Skip if not locked - items drop normally
        if (!ent.Comp.IsLocked)
            return;

        // Skip if broken (pried open) - items drop normally
        if (ent.Comp.IsBroken)
            return;

        // Get storage contents
        if (!TryComp<EntityStorageComponent>(ent.Owner, out var storage))
            return;

        var contents = storage.Contents.ContainedEntities.ToList();
        if (contents.Count == 0)
            return;

        // Calculate survival rate based on Luck
        // Default 5 for entities without CFSpecialComponent
        var luck = CFSpecial.DefaultStatValue;
        if (ent.Comp.LastAttacker != null && HasComp<CFSpecialComponent>(ent.Comp.LastAttacker.Value))
            luck = _special.GetStat(ent.Comp.LastAttacker.Value, CFSpecialStatType.Luck);

        var survivalRate = CFLuckModifierSystem.GetItemSurvivalRate(luck);
        var coords = Transform(ent.Owner).Coordinates;
        var destroyedCount = 0;

        foreach (var item in contents)
        {
            _container.Remove(item, storage.Contents);

            // Living entities are ejected safely - never destroyed
            if (HasComp<BodyComponent>(item))
            {
                Transform(item).Coordinates = coords;
                continue;
            }

            if (_random.Prob(survivalRate))
            {
                // Item survives
                Transform(item).Coordinates = coords;
            }
            else
            {
                // Item destroyed - replace with trash
                Del(item);
                Spawn(TrashPrototype, coords.Offset(_random.NextVector2(0.3f)));
                destroyedCount++;
            }
        }

        // Show popup above attacker's head
        if (destroyedCount > 0 && ent.Comp.LastAttacker != null)
        {
            _popup.PopupEntity(
                Loc.GetString("cf-special-lock-items-destroyed", ("count", destroyedCount)),
                ent.Comp.LastAttacker.Value,
                ent.Comp.LastAttacker.Value,
                PopupType.MediumCaution
            );
        }
    }
}
