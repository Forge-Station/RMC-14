namespace Content.Client._Forge.Special.Modifiers;

/// <summary>
///     Client-side Agility modifier system.
///     Provides client-side prediction for Agility-based modifiers.
///     All subscriptions are in the shared base class.
/// </summary>
public sealed class CFAgilityModifierSystem : Shared._Forge.Special.Modifiers.CFAgilityModifierSystem
{
    // All Agility modifiers are handled by the shared base class for prediction.
    // Movement speed, melee attack rate, and wield speed all need to be predicted client-side.
}
