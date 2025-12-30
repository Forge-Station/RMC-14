using Content.Server.DoAfter;
using Content.Shared._Forge.Crafting;
using Content.Shared._Forge.Crafting.Components;
using Content.Shared._Forge.Crafting.Events;
using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared.DoAfter;
using Content.Shared.Interaction;
using Content.Shared.Stacks;

namespace Content.Server._Forge.Crafting;

/// <summary>
/// Server system for light crafting (InteractUsing-based crafting).
/// Handles recipe matching, ingredient consumption, and result spawning.
/// </summary>
public sealed class CFLightCraftingSystem : CFSharedLightCraftingSystem
{
    [Dependency] private readonly DoAfterSystem _doAfter = null!;
    [Dependency] private readonly SharedTransformSystem _transform = null!;

    private ISawmill _sawmill = null!;

    public override void Initialize()
    {
        base.Initialize();

        _sawmill = Logger.GetSawmill("cf_light_craft");

        SubscribeLocalEvent<CFCraftableComponent, InteractUsingEvent>(OnInteractUsing);
        SubscribeLocalEvent<CFCraftableComponent, CFLightCraftDoAfterEvent>(OnLightCraftFinished);
    }

    private void OnInteractUsing(Entity<CFCraftableComponent> target, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        if (!TryFindRecipe(target, args.Used, out var recipe, out var swapped))
            return;

        if (recipe == null)
            return;

        args.Handled = true;
        StartLightCraft(args.User, target, args.Used, recipe, swapped);
    }

    private void OnLightCraftFinished(Entity<CFCraftableComponent> target, ref CFLightCraftDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        if (args.Target == null || args.Used == null)
            return;

        if (!Proto.TryIndex(args.RecipeId, out var recipe))
            return;

        if (!EntityManager.EntityExists(args.Target.Value) || !EntityManager.EntityExists(args.Used.Value))
            return;

        if (!TryFindRecipe(args.Target.Value, args.Used.Value, out var currentRecipe, out var currentSwapped))
            return;

        if (currentRecipe == null || currentRecipe.ID != recipe.ID || currentSwapped != args.Swapped)
            return;

        ExecuteLightCraft(args.Target.Value, args.Used.Value, recipe, args.Step, args.Swapped);
        args.Handled = true;
    }

    private void StartLightCraft(
        EntityUid user,
        EntityUid target,
        EntityUid used,
        CFLightCraftingPrototype recipe,
        bool swapped)
    {
        var recipeStep = recipe.Step;

        var doAfterArgs = new DoAfterArgs(
            EntityManager,
            user,
            TimeSpan.FromSeconds(recipeStep.Time),
            new CFLightCraftDoAfterEvent(recipe.ID, recipeStep, swapped),
            target,
            target,
            used)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
            BlockDuplicate = true
        };

        _doAfter.TryStartDoAfter(doAfterArgs);
        _sawmill.Debug($"Started light craft: {recipe.ID}, swapped: {swapped}");
    }

    private void ExecuteLightCraft(
        EntityUid target,
        EntityUid used,
        CFLightCraftingPrototype recipe,
        CFLightCraftStep step,
        bool swapped)
    {
        var firstEntity = swapped ? used : target;
        var secondEntity = swapped ? target : used;

        var spawnCoords = _transform.GetMapCoordinates(target);
        var rotation = Transform(target).LocalRotation;

        ConsumeIngredient(firstEntity, step.KeepFirst, step.AmountFirst);
        ConsumeIngredient(secondEntity, step.KeepSecond, step.AmountSecond);

        foreach (var resultProto in recipe.Results)
        {
            var resultEntity = Spawn(resultProto, spawnCoords);

            if (TryComp(resultEntity, out TransformComponent? xform))
            {
                xform.LocalRotation = rotation;
            }

            _sawmill.Debug($"Spawned result: {resultProto}");
        }
    }

    private void ConsumeIngredient(EntityUid entity, bool keep, int amount)
    {
        if (keep)
        {
            _sawmill.Debug($"Keeping ingredient: {entity}");
            return;
        }

        if (TryComp<StackComponent>(entity, out var stack))
        {
            if (stack.Count <= amount)
            {
                QueueDel(entity);
                _sawmill.Debug($"Deleted stack entity: {entity}");
            }
            else
            {
                StackSystem.SetCount(entity, stack.Count - amount, stack);
                _sawmill.Debug($"Reduced stack count by {amount}: {entity}");
            }
        }
        else
        {
            QueueDel(entity);
            _sawmill.Debug($"Deleted entity: {entity}");
        }
    }
}
