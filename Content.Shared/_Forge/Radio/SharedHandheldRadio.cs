using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Radio;

[Serializable, NetSerializable]
public enum HandheldRadioUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class HandheldRadioBoundUIState(
    bool micEnabled,
    bool speakerEnabled,
    int frequency,
    int minFrequency,
    int maxFrequency,
    int[]? recentFrequencies = null) : BoundUserInterfaceState
{
    public bool MicEnabled { get; init; } = micEnabled;
    public bool SpeakerEnabled { get; init; } = speakerEnabled;
    public int Frequency { get; init; } = frequency;
    public int MinFrequency { get; init; } = minFrequency;
    public int MaxFrequency { get; init; } = maxFrequency;
    public int[] RecentFrequencies { get; init; } = recentFrequencies ?? Array.Empty<int>();
}

[Serializable, NetSerializable]
public sealed class ToggleHandheldRadioMicMessage(bool enabled) : BoundUserInterfaceMessage
{
    public bool Enabled { get; init; } = enabled;
}

[Serializable, NetSerializable]
public sealed class ToggleHandheldRadioSpeakerMessage(bool enabled) : BoundUserInterfaceMessage
{
    public bool Enabled { get; init; } = enabled;
}

[Serializable, NetSerializable]
public sealed class SelectHandheldRadioFrequencyMessage(int? frequency) : BoundUserInterfaceMessage
{
    public int? Frequency { get; init; } = frequency;
}
