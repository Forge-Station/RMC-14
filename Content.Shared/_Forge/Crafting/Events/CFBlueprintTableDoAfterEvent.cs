using Content.Shared._Forge.Crafting.UI;
using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Crafting.Events;

[Serializable, NetSerializable]
public sealed partial class CFBlueprintTableDoAfterEvent : DoAfterEvent
{
    [DataField(required: true)]
    public CFBlueprintTableOperation Operation;

    public CFBlueprintTableDoAfterEvent()
    {
    }

    public CFBlueprintTableDoAfterEvent(CFBlueprintTableOperation operation)
    {
        Operation = operation;
    }

    public override DoAfterEvent Clone()
    {
        return new CFBlueprintTableDoAfterEvent(Operation);
    }
}
