namespace Content.Client._Forge.Special.Modifiers;

/// <summary>
///     Client-side Evasion modifier system.
///     Provides client-side prediction for Agility + Luck evasion modifiers.
///     All subscriptions are in the shared base class.
/// </summary>
public sealed class CFEvasionModifierSystem : Shared._Forge.Special.Modifiers.CFEvasionModifierSystem
{
    // All evasion modifiers are handled by the shared base class for prediction.
    // Evasion affects projectile hit chance calculation which needs prediction.
}
