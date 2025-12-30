using Content.Shared._Forge.Crafting.Components;
using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared.Examine;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Crafting;

/// <summary>
/// Server system for skins kit items.
/// Handles examine event to display all light crafting recipes where this item participates.
/// </summary>
public sealed class CFSkinsKitSystem : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _proto = null!;

    private readonly Dictionary<string, string> _descriptionsByKit = new();

    public override void Initialize()
    {
        base.Initialize();

        CacheKitDescriptions();

        SubscribeLocalEvent<CFSkinsKitComponent, ExaminedEvent>(OnSkinsKitExamine);
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<CFLightCraftingPrototype>())
        {
            CacheKitDescriptions();
        }
    }

    private void OnSkinsKitExamine(Entity<CFSkinsKitComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        if (!TryComp(ent, out MetaDataComponent? meta) || meta.EntityPrototype == null)
            return;

        var entityProtoId = meta.EntityPrototype.ID;
        if (!_descriptionsByKit.TryGetValue(entityProtoId, out var description))
            return;

        args.PushMarkup(description);
    }

    private void CacheKitDescriptions()
    {
        _descriptionsByKit.Clear();

        foreach (var recipe in _proto.EnumeratePrototypes<CFLightCraftingPrototype>())
        {
            var step = recipe.Step;

            string? kitProtoId = null;
            string? consumedIngredient = null;

            if (step is { KeepFirst: true, FirstIsTag: false })
            {
                kitProtoId = step.FirstIngredient;
                consumedIngredient = step.SecondIngredient;
            }
            else if (step is { KeepSecond: true, SecondIsTag: false })
            {
                kitProtoId = step.SecondIngredient;
                consumedIngredient = step.FirstIngredient;
            }

            if (kitProtoId == null || consumedIngredient == null)
                continue;

            if (!_proto.TryIndex<EntityPrototype>(consumedIngredient, out var ingredientProto))
                continue;

            if (!_descriptionsByKit.TryGetValue(kitProtoId, out var description))
            {
                var header = Loc.GetString("cf-lightcraft-skins-recipes");
                description = header;
            }

            var appended = false;

            foreach (var resultProtoId in recipe.Results)
            {
                if (!_proto.TryIndex(resultProtoId, out var resultProto))
                    continue;

                var recipeText = Loc.GetString(
                    "cf-lightcraft-skins-recipe-line",
                    ("ingredient", ingredientProto.Name),
                    ("result", resultProto.Name),
                    ("arrow", Loc.GetString("cf-lightcraft-arrow")));
                description += "\n" + recipeText;
                appended = true;
            }

            if (appended)
                _descriptionsByKit[kitProtoId] = description;
        }
    }
}
