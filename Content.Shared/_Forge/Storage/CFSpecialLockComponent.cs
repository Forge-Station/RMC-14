using Robust.Shared.Audio;
using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Storage;

/// <summary>
///     A lock component that requires SPECIAL stats (Strength/Agility) to open.
///     Can be opened via crowbar (breaks lock) or screwdriver (lock stays intact).
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(CFSpecialLockSystem))]
public sealed partial class CFSpecialLockComponent : Component
{
    #region Lock State

    /// <summary>
    ///     Whether the lock is currently locked.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool IsLocked = true;

    /// <summary>
    ///     Whether the lock has been broken (by crowbar prying).
    ///     Broken locks cannot be re-locked.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool IsBroken;

    /// <summary>
    ///     The entity that locked this crate with a lockpick.
    ///     This entity can unlock it instantly without any checks or DoAfter.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid? LockedByUid;

    /// <summary>
    ///     Tracks the last entity that damaged this crate (for Luck calculation on destruction).
    ///     Not networked - only needed server-side.
    /// </summary>
    [ViewVariables]
    public EntityUid? LastAttacker;

    #endregion

    #region SPECIAL Requirements

    /// <summary>
    ///     Minimum Strength required to pry open with crowbar.
    ///     Set to 0 to disable crowbar prying.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int RequiredStrength;

    /// <summary>
    ///     Minimum Agility required to lockpick with screwdriver.
    ///     Set to 0 to disable screwdriver lockpicking.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int RequiredAgility;

    #endregion

    #region Spawn Randomization

    /// <summary>
    ///     Minimum Strength requirement when spawned (randomized on MapInit).
    /// </summary>
    [DataField]
    public int MinStrength;

    /// <summary>
    ///     Maximum Strength requirement when spawned (randomized on MapInit).
    /// </summary>
    [DataField]
    public int MaxStrength;

    /// <summary>
    ///     Minimum Agility requirement when spawned (randomized on MapInit).
    /// </summary>
    [DataField]
    public int MinAgility;

    /// <summary>
    ///     Maximum Agility requirement when spawned (randomized on MapInit).
    /// </summary>
    [DataField]
    public int MaxAgility;

    #endregion

    #region Timing

    /// <summary>
    ///     Base time to pry open with crowbar (at Strength 5).
    ///     Modified by Brute Force (CFStrengthModifierSystem).
    /// </summary>
    [DataField]
    public float BasePryTime = 7.5f;

    /// <summary>
    ///     Base time to lockpick with screwdriver (at Agility 5).
    ///     Modified by lockpicking speed (CFAgilityModifierSystem).
    /// </summary>
    [DataField]
    public float BaseLockpickTime = 7.5f;

    #endregion

    #region Sounds

    /// <summary>
    ///     Sound played when prying with crowbar.
    /// </summary>
    [DataField]
    public SoundSpecifier PrySound = new SoundPathSpecifier("/Audio/Items/crowbar.ogg");

    /// <summary>
    ///     Sound played when lockpicking with screwdriver.
    /// </summary>
    [DataField]
    public SoundSpecifier LockpickSound = new SoundPathSpecifier("/Audio/Items/screwdriver2.ogg");

    #endregion
}
