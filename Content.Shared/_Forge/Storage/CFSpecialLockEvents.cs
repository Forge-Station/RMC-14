using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Storage;

/// <summary>
///     Event raised to calculate lockpicking time modifier based on Agility.
///     Handled by CFAgilityModifierSystem.
/// </summary>
[ByRefEvent]
public record struct CFGetLockpickTimeModifierEvent
{
    /// <summary>
    ///     The user attempting to lockpick.
    /// </summary>
    public readonly EntityUid User;

    /// <summary>
    ///     Time modifier (multiplier). Default 1.0.
    ///     Higher Agility should reduce this.
    /// </summary>
    public float TimeModifier;

    /// <summary>
    ///     Base time for the lockpicking action.
    /// </summary>
    public float BaseTime;

    public CFGetLockpickTimeModifierEvent(EntityUid user, float baseTime = 5.0f)
    {
        User = user;
        TimeModifier = 1.0f;
        BaseTime = baseTime;
    }
}

/// <summary>
///     DoAfter event for lockpicking with screwdriver.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFLockpickDoAfterEvent : SimpleDoAfterEvent;

/// <summary>
///     DoAfter event for re-locking with screwdriver.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFRelockDoAfterEvent : SimpleDoAfterEvent;

/// <summary>
///     DoAfter event for prying open with crowbar.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFPryDoAfterEvent : SimpleDoAfterEvent;

/// <summary>
///     Event raised to calculate prying time modifier based on Strength.
///     Handled by CFStrengthModifierSystem.
/// </summary>
[ByRefEvent]
public record struct CFGetPryTimeModifierEvent
{
    /// <summary>
    ///     The user attempting to pry.
    /// </summary>
    public readonly EntityUid User;

    /// <summary>
    ///     Time modifier (multiplier). Default 1.0.
    ///     Higher Strength should reduce this.
    /// </summary>
    public float TimeModifier;

    /// <summary>
    ///     Base time for the prying action.
    /// </summary>
    public float BaseTime;

    public CFGetPryTimeModifierEvent(EntityUid user, float baseTime = 7.5f)
    {
        User = user;
        TimeModifier = 1.0f;
        BaseTime = baseTime;
    }
}
