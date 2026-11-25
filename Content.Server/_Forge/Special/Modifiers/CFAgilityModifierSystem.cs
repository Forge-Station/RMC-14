namespace Content.Server._Forge.Special.Modifiers;

/// <summary>
///     Server-side Agility modifier system.
///     All Agility modifiers (movement speed, melee attack rate, wield speed)
///     are handled by the shared base class for client-side prediction.
/// </summary>
public sealed class CFAgilityModifierSystem : Shared._Forge.Special.Modifiers.CFAgilityModifierSystem
{
    // All Agility modifiers are handled by the shared base class.
    // Movement speed requires prediction, so all events are subscribed in shared code.
}
