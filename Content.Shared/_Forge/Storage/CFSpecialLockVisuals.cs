using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Storage;

/// <summary>
///     Visual states for SPECIAL-locked crates.
/// </summary>
[Serializable, NetSerializable]
public enum CFSpecialLockVisuals : byte
{
    /// <summary>
    ///     Whether the lock is currently locked.
    /// </summary>
    IsLocked,

    /// <summary>
    ///     Whether the lock has been broken by prying.
    /// </summary>
    IsBroken
}
