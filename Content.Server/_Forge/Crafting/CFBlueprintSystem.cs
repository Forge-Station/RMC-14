using System.Text;
using Content.Shared._Forge.Crafting.Components;
using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared.Examine;
using Content.Shared.Tag;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Crafting;

/// <summary>
/// Server system for blueprint items.
/// Handles examine event to display recipe details including ingredients, workbench, and restrictions.
/// </summary>
public sealed class CFBlueprintSystem : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _proto = null!;
    [Dependency] private readonly TagSystem _tag = null!;
    [Dependency] private readonly IComponentFactory _componentFactory = null!;

    private ISawmill _sawmill = null!;
    private readonly Dictionary<string, string> _descriptionsByBlueprint = new();
    private readonly Dictionary<string, string> _workbenchNamesById = new();

    private const string WorkbenchTag = "CFWorkbench";

    public override void Initialize()
    {
        base.Initialize();

        _sawmill = Logger.GetSawmill("cf_blueprint");

        CacheWorkbenchNames();
        CacheBlueprintDescriptions();

        SubscribeLocalEvent<CFBlueprintComponent, ComponentInit>(OnBlueprintInit);
        SubscribeLocalEvent<CFBlueprintComponent, ExaminedEvent>(OnBlueprintExamine);
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);
    }

    private void OnBlueprintInit(EntityUid uid, CFBlueprintComponent component, ComponentInit args)
    {
        component.Generation = Math.Clamp(component.Generation, 0, 3);

        if (component.Generation >= 3)
            component.MaxUses = 1;

        component.MaxUses = Math.Max(component.MaxUses, 0);

        component.UsesRemaining = component.UsesRemaining < 0
            ? component.MaxUses
            : Math.Clamp(component.UsesRemaining, 0, component.MaxUses);

        Dirty(uid, component);
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<CFCraftingPrototype>() || args.WasModified<EntityPrototype>())
        {
            CacheWorkbenchNames();
            CacheBlueprintDescriptions();
        }
    }

    private void OnBlueprintExamine(Entity<CFBlueprintComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        var blueprintId = ent.Comp.Blueprint.Id;
        if (!_descriptionsByBlueprint.TryGetValue(blueprintId, out var description))
        {
            if (!_proto.TryIndex(ent.Comp.Blueprint, out var recipe))
            {
                _sawmill.Warning($"Blueprint '{blueprintId}' not found; examine skipped.");
                return;
            }

            CacheWorkbenchNames();
            description = BuildDescription(recipe);
            _descriptionsByBlueprint[blueprintId] = description;
            _sawmill.Warning($"Blueprint '{blueprintId}' description was missing in cache; rebuilt on examine.");
        }

        var sb = new StringBuilder(description.Length + 128);
        sb.AppendLine(description);

        sb.AppendLine(Loc.GetString("cf-blueprint-generation", ("gen", ent.Comp.Generation)));

        if (ent.Comp.InfiniteUses)
        {
            sb.AppendLine(Loc.GetString(
                "cf-blueprint-uses",
                ("remaining", "∞"),
                ("max", "∞")));
        }
        else
        {
            var maxUses = Math.Max(ent.Comp.MaxUses, 0);
            var remainingUses = ent.Comp.UsesRemaining < 0
                ? maxUses
                : Math.Clamp(ent.Comp.UsesRemaining, 0, maxUses);

            sb.AppendLine(Loc.GetString(
                "cf-blueprint-uses",
                ("remaining", remainingUses),
                ("max", maxUses)));

            if (remainingUses <= 0)
                sb.AppendLine(Loc.GetString("cf-blueprint-status-faded"));
        }

        args.PushMarkup(sb.ToString().TrimEnd());
    }

    private void CacheWorkbenchNames()
    {
        _workbenchNamesById.Clear();

        foreach (var proto in _proto.EnumeratePrototypes<EntityPrototype>())
        {
            if (!proto.TryGetComponent<TagComponent>(out var tagComp, _componentFactory))
                continue;

            if (!_tag.HasTag(tagComp, WorkbenchTag))
                continue;

            _workbenchNamesById[proto.ID] = proto.Name;
        }

        if (_workbenchNamesById.Count == 0)
        {
            _sawmill.Warning($"No workbenches found with tag '{WorkbenchTag}'");
        }
    }

    private void CacheBlueprintDescriptions()
    {
        _descriptionsByBlueprint.Clear();

        foreach (var recipe in _proto.EnumeratePrototypes<CFCraftingPrototype>())
        {
            _descriptionsByBlueprint[recipe.ID] = BuildDescription(recipe);
        }
    }

    private string BuildDescription(CFCraftingPrototype recipe)
    {
        var sb = new StringBuilder();

        var workbenchName = Loc.GetString("cf-blueprint-any-workbench");
        if (recipe.RequiredWorkbench != null &&
            _workbenchNamesById.TryGetValue(recipe.RequiredWorkbench.Value.Id, out var name))
        {
            workbenchName = name;
        }
        sb.AppendLine($"{Loc.GetString("cf-blueprint-workbench")}: {workbenchName}");

        if (recipe.AvailableFaction.Count > 0)
        {
            sb.AppendLine($"{Loc.GetString("cf-blueprint-available-faction")}:");
            foreach (var factionId in recipe.AvailableFaction)
            {
                if (_proto.TryIndex(factionId, out var dept))
                {
                    sb.AppendLine($"  - {Loc.GetString($"department-{dept.ID}")}");
                }
            }
        }

        if (recipe.AvailableJobs.Count > 0)
        {
            sb.AppendLine($"{Loc.GetString("cf-blueprint-available-jobs")}:");
            foreach (var jobId in recipe.AvailableJobs)
            {
                if (_proto.TryIndex(jobId, out var job))
                {
                    sb.AppendLine($"  - {job.LocalizedName}");
                }
            }
        }

        sb.AppendLine(Loc.GetString("cf-blueprint-ingredients"));
        foreach (var req in recipe.Requirements)
        {
            var reqTitle = req.GetRequirementTitle(_proto);
            sb.AppendLine($"  - {reqTitle}");
        }

        sb.AppendLine(Loc.GetString("cf-blueprint-result"));
        if (_proto.TryIndex(recipe.Result, out var resultProto))
        {
            var countSuffix = recipe.ResultCount > 1 ? $" x{recipe.ResultCount}" : string.Empty;
            sb.AppendLine($"  - {resultProto.Name}{countSuffix}");
        }

        return sb.ToString().TrimEnd();
    }
}
