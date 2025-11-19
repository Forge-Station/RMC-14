using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Environment;

/// <summary>
///     Represents the phase/time of day in the day/night cycle.
/// </summary>
[Serializable, NetSerializable]
public enum CFDayPhase : byte
{
    DeepNight,
    Night,
    Dawn,
    Morning,
    Day,
    Afternoon,
    Evening,
    LateEvening,
}
