using Robust.Shared.Prototypes;
using Robust.Shared.Maths;

namespace Content.Shared._Forge.Environment;

[Prototype("biomeForgeSettings")]
public sealed class BiomePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField("dayDurationMinutes")]
    public float DayDurationMinutes { get; private set; }

    [DataField("dayDurationJitter")]
    public float DayDurationJitter { get; private set; }

    // Temperature
    [DataField("temperatureBase")]
    public float TemperatureBase { get; private set; }

    [DataField("temperatureAmplitude")]
    public float TemperatureAmplitude { get; private set; }

    [DataField("temperatureJitter")]
    public float TemperatureJitter { get; private set; }

    // Clouds
    [DataField("cloudMinEvents")]
    public int CloudMinEvents { get; private set; }

    [DataField("cloudMaxEvents")]
    public int CloudMaxEvents { get; private set; }

    [DataField("cloudMinDuration")]
    public float CloudMinDuration { get; private set; }

    [DataField("cloudMaxDuration")]
    public float CloudMaxDuration { get; private set; }

    [DataField("cloudFadeInSeconds")]
    public float CloudFadeInSeconds { get; private set; }

    [DataField("cloudFadeOutSeconds")]
    public float CloudFadeOutSeconds { get; private set; }

    // Light
    [DataField("lightMinLevel")]
    public float LightMinLevel { get; private set; }

    [DataField("lightMaxLevel")]
    public float LightMaxLevel { get; private set; }

    [DataField("lightClipLevel")]
    public float LightClipLevel { get; private set; }

    [DataField("lightOriginalColor")]
    public Color LightOriginalColor { get; private set; }

    // Fog
    [DataField("fogMinAlpha")]
    public float FogMinAlpha { get; private set; } = 0f;

    [DataField("fogMaxAlpha")]
    public float FogMaxAlpha { get; private set; } = 0.35f;

    [DataField("fogColor")]
    public Color FogColor { get; private set; } = Color.White;

    [DataField("fogFadeInSeconds")]
    public float FogFadeInSeconds { get; private set; } = 10f;

    [DataField("fogFadeOutSeconds")]
    public float FogFadeOutSeconds { get; private set; } = 10f;
}
