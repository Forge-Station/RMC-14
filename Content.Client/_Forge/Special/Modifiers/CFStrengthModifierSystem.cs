namespace Content.Client._Forge.Special.Modifiers;

/// <summary>
///     Client-side Strength modifier system.
///     Provides client-side prediction for melee damage modifications.
///     BeforeThrowEvent is server-only, so no throw handling here.
/// </summary>
public sealed class CFStrengthModifierSystem : Shared._Forge.Special.Modifiers.CFStrengthModifierSystem
{
    // Melee damage prediction is handled by the base class (GetMeleeDamageEvent subscription)
    // BeforeThrowEvent is server-only - HandsSystem.TryThrow only exists on server
}
