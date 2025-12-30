namespace Content.Shared._Forge.Crafting.Events;

/// <summary>
/// Event raised on workbench to collect available resources for crafting.
/// Systems can subscribe to this event to add resources from various sources
/// (storage containers, surface items, connected machines, etc.)
/// </summary>
public sealed class CFWorkbenchGetResourcesEvent : EntityEventArgs
{
    public HashSet<EntityUid> Resources { get; } = new();

    public void AddResource(EntityUid resource)
    {
        Resources.Add(resource);
    }

    public void RemoveResource(EntityUid resource)
    {
        Resources.Remove(resource);
    }

    public void AddResources(IEnumerable<EntityUid> resources)
    {
        foreach (var resource in resources)
        {
            Resources.Add(resource);
        }
    }
}
