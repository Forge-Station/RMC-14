using Robust.Shared.Audio;
using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Storage;

/// <summary>
///     Component for lockpick items with Fallout-style features.
///     Works alongside Tool component with "Lockpicking" quality for hybrid approach:
///     - Tool quality provides vanilla compatibility and examine text
///     - This component provides durability, break chance, and skill bonuses
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(CFSpecialLockSystem))]
public sealed partial class CFLockpickComponent : Component
{
    /// <summary>
    ///     Current durability of the lockpick. When it reaches 0, the lockpick breaks.
    ///     Set to 0 to make lockpick unbreakable.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int Durability = 100;

    /// <summary>
    ///     Maximum durability for display purposes.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int MaxDurability = 100;

    /// <summary>
    ///     Durability lost per lockpicking attempt (success or failure).
    ///     Set to 0 to disable durability loss.
    /// </summary>
    [DataField]
    public int DurabilityPerUse = 10;

    /// <summary>
    ///     Chance (0.0 - 1.0) for the lockpick attempt to fail completely.
    ///     When triggered, the lock stays locked but the lockpick survives (unless BreakChanceOnFail also triggers).
    ///     Modified by Luck stat.
    /// </summary>
    [DataField]
    public float FailChance = 0.0f;

    /// <summary>
    ///     Base chance (0.0 - 1.0) for the lockpick to break during the lockpicking process.
    ///     Checked FIRST - if this triggers, the lockpick breaks and the attempt aborts.
    ///     Modified by Luck stat.
    /// </summary>
    [DataField]
    public float BreakChance = 0.0f;

    /// <summary>
    ///     Additional chance (0.0 - 1.0) for the lockpick to break on a SUCCESSFUL pick.
    ///     The lock is unlocked, but the lockpick breaks afterward.
    ///     Modified by Luck stat.
    /// </summary>
    [DataField]
    public float BreakChanceOnSuccess = 0.0f;

    /// <summary>
    ///     Additional chance (0.0 - 1.0) for the lockpick to break on a FAILED attempt.
    ///     The lock stays locked, and the lockpick breaks.
    ///     Modified by Luck stat.
    /// </summary>
    [DataField]
    public float BreakChanceOnFail = 0.0f;

    /// <summary>
    ///     Bonus to effective Agility when using this lockpick.
    ///     Master lockpicks might give +2, crude picks might give -1.
    /// </summary>
    [DataField]
    public int AgilityBonus = 0;

    /// <summary>
    ///     Speed multiplier for lockpicking with this tool.
    ///     1.0 = normal speed, 2.0 = twice as fast, 0.5 = half speed.
    /// </summary>
    [DataField]
    public float SpeedMultiplier = 1.0f;

    /// <summary>
    ///     Sound played when the lockpick breaks.
    /// </summary>
    [DataField]
    public SoundSpecifier? BreakSound = new SoundPathSpecifier("/Audio/Effects/metal_break1.ogg");
}
