using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Forge.Factions;

/// <summary>
///     Defines a primary faction for the Fallout reputation system.
///     This is separate from NpcFactionPrototype - used for player factions with dynamic reputation.
/// </summary>
/// <remarks>
///     Each entity can only belong to ONE primary faction (immutable after assignment).
///     All factions start with neutral global reputation (0) with each other.
/// </remarks>
[Prototype("cfPrimaryFaction")]
public sealed partial class CFPrimaryFactionPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    ///     Display name localization key.
    /// </summary>
    [DataField(required: true)]
    public LocId Name = default!;

    /// <summary>
    ///     Description localization key.
    /// </summary>
    [DataField]
    public LocId? Description;

    /// <summary>
    ///     Faction color for UI display.
    /// </summary>
    [DataField]
    public Color Color = Color.White;

    /// <summary>
    ///     Icon for faction display in UI.
    /// </summary>
    [DataField]
    public SpriteSpecifier? Icon;
}
