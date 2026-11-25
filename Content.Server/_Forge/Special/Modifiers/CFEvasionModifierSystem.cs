namespace Content.Server._Forge.Special.Modifiers;

/// <summary>
///     Server-side Evasion modifier system.
///     All Agility + Luck evasion modifiers are handled by the shared base class
///     for client-side prediction.
/// </summary>
public sealed class CFEvasionModifierSystem : Shared._Forge.Special.Modifiers.CFEvasionModifierSystem
{
    // All evasion modifiers are handled by the shared base class.
    // Evasion values sync via EvasionComponent network state.
}
