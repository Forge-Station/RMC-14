using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Crafting.Events;

/// <summary>
/// DoAfter event for recycler workbench batch processing.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFRecyclerDoAfterEvent : DoAfterEvent
{
    [DataField]
    public int ItemCount;

    public CFRecyclerDoAfterEvent()
    {
    }

    public CFRecyclerDoAfterEvent(int itemCount)
    {
        ItemCount = itemCount;
    }

    public override DoAfterEvent Clone()
    {
        return new CFRecyclerDoAfterEvent(ItemCount);
    }
}
