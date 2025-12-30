using Content.Shared._Forge.Crafting.Requirements;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Crafting.Prototypes;

/// <summary>
/// Prototype for defining operations in the blueprint table (Restore, Copy, etc.).
/// Defines requirements, duration, and effects.
/// </summary>
[Prototype("CFBlueprintOperation")]
public sealed class CFBlueprintOperationPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = null!;

    [DataField]
    public List<CFCraftRequirement> Requirements = new();

    [DataField]
    public float Time = 2.0f;

    [DataField]
    public SoundSpecifier? Sound;
}
