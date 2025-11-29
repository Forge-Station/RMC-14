using System;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Radio;

[Serializable, NetSerializable]
public enum HandheldRadioUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class HandheldRadioBoundUIState : BoundUserInterfaceState
{
    public bool MicEnabled { get; init; }
    public bool SpeakerEnabled { get; init; }
    public int Frequency { get; init; }
    public int[] RecentFrequencies { get; init; }

    public HandheldRadioBoundUIState(bool micEnabled, bool speakerEnabled, int frequency, int[]? recentFrequencies = null)
    {
        MicEnabled = micEnabled;
        SpeakerEnabled = speakerEnabled;
        Frequency = frequency;
        RecentFrequencies = recentFrequencies ?? Array.Empty<int>();
    }
}

[Serializable, NetSerializable]
public sealed class ToggleHandheldRadioMicMessage : BoundUserInterfaceMessage
{
    public bool Enabled { get; init; }

    public ToggleHandheldRadioMicMessage(bool enabled)
    {
        Enabled = enabled;
    }
}

[Serializable, NetSerializable]
public sealed class ToggleHandheldRadioSpeakerMessage : BoundUserInterfaceMessage
{
    public bool Enabled { get; init; }

    public ToggleHandheldRadioSpeakerMessage(bool enabled)
    {
        Enabled = enabled;
    }
}

[Serializable, NetSerializable]
public sealed class SelectHandheldRadioFrequencyMessage : BoundUserInterfaceMessage
{
    public int? Frequency { get; init; }

    public SelectHandheldRadioFrequencyMessage(int? frequency)
    {
        Frequency = frequency;
    }
}
