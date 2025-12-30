namespace Content.Server._Forge.Radio;

[RegisterComponent]
public sealed partial class ForgeHandheldRadioComponent : Component
{
    [DataField]
    public int Frequency = 1330;

    [DataField]
    public int MinFrequency = 1000;

    [DataField]
    public int MaxFrequency = 3000;

    [DataField]
    public List<int> RecentFrequencies = new();
}
