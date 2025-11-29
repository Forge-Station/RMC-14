using System.Collections.Generic;

namespace Content.Server._Forge.Radio;

[RegisterComponent]
public sealed partial class ForgeHandheldRadioComponent : Component
{
    [DataField("frequency")]
    public int Frequency = 1330;

    [DataField("minFrequency")]
    public int MinFrequency = 1000;

    [DataField("maxFrequency")]
    public int MaxFrequency = 3000;

    [DataField("recentFrequencies")]
    public List<int> RecentFrequencies = new();

    [DataField("powerRequired")]
    public bool PowerRequired = false;
}
