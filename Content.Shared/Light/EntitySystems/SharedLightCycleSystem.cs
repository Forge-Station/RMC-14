using Content.Shared.Light.Components;
using Robust.Shared.Map.Components;

namespace Content.Shared.Light.EntitySystems;

public abstract class SharedLightCycleSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<LightCycleComponent, MapInitEvent>(OnCycleMapInit);
        SubscribeLocalEvent<LightCycleComponent, ComponentShutdown>(OnCycleShutdown);
    }

    protected virtual void OnCycleMapInit(Entity<LightCycleComponent> ent, ref MapInitEvent args)
    {
        if (TryComp(ent.Owner, out MapLightComponent? mapLight))
        {
            ent.Comp.OriginalColor = mapLight.AmbientLightColor;
            Dirty(ent);
        }
    }

    private void OnCycleShutdown(Entity<LightCycleComponent> ent, ref ComponentShutdown args)
    {
        if (TryComp(ent.Owner, out MapLightComponent? mapLight))
        {
            mapLight.AmbientLightColor = ent.Comp.OriginalColor;
            Dirty(ent.Owner, mapLight);
        }
    }

    public void SetOffset(Entity<LightCycleComponent> entity, TimeSpan offset)
    {
        entity.Comp.Offset = offset;
        var ev = new LightCycleOffsetEvent(offset);

        RaiseLocalEvent(entity, ref ev);
        Dirty(entity);
    }

    public static Color GetColor(Entity<LightCycleComponent> cycle, Color color, float time)
    {
        if (cycle.Comp.Enabled)
        {
            var lightLevel = CalculateLightLevel(cycle.Comp, time);
            var colorLevel = CalculateColorLevel(cycle.Comp, time);
            return new Color(
                (byte)Math.Min(255, color.RByte * colorLevel.R * lightLevel),
                (byte)Math.Min(255, color.GByte * colorLevel.G * lightLevel),
                (byte)Math.Min(255, color.BByte * colorLevel.B * lightLevel)
            );
        }

        return color;
    }

    /// <summary>
    /// Calculates light intensity as a function of time.
    /// </summary>
    public static double CalculateLightLevel(LightCycleComponent comp, float time)
    {
        var waveLength = MathF.Max(1, (float) comp.Duration.TotalSeconds);
        var crest = MathF.Max(0f, comp.MaxLightLevel);
        var shift = MathF.Max(0f, comp.MinLightLevel);
        
        // Forge: Choose between piecewise (realistic) or legacy sine-based calculation
        if (comp.UsePiecewiseLightCycle)
        {
            // Forge: Advanced 8-stage schedule
            // We boost the "shift" (MinLevel) for the moonlight phase calculation to ensure it's not too dark
            return Math.Min(comp.ClipLight, CalculateAdvancedSchedule(time, waveLength, crest, shift));
        }
        else
        {
            // Legacy sine-based calculation for backward compatibility
            return Math.Min(comp.ClipLight, CalculateCurve(time, waveLength, crest, shift, 6));
        }
    }

    /// <summary>
    /// It is important to note that each color must have a different exponent, to modify how early or late one color should stand out in relation to another.
    /// This "simulates" what the atmosphere does and is what generates the effect of dawn and dusk.
    /// The blue component must be a cosine function with half period, so that its minimum is at dawn and dusk, generating the "warm" color corresponding to these periods.
    /// As you can see in the values, the maximums of the function serve more to define the curve behavior,
    /// they must be "clipped" so as not to distort the original color of the lighting. In practice, the maximum values, in fact, are the clip thresholds.
    /// </summary>
    public static Color CalculateColorLevel(LightCycleComponent comp, float time)
    {
        var waveLength = MathF.Max(1f, (float) comp.Duration.TotalSeconds);

        // Forge: If using piecewise light cycle, use the same logic for colors to ensure they match the brightness plateau
        if (comp.UsePiecewiseLightCycle)
        {
            // Forge: Advanced 8-stage schedule for Color
            // We calculate a scalar interpolation factor (0 to 1) for each channel or mix colors directly.
            // To keep it robust, we will interpolate the R, G, B values using the schedule.
            
            // Define Key Colors based on component settings
            // Forge: In the legacy system, the Blue channel peaked at midnight (MaxLevel).
            // We replicate this but tone it down (0.6x) to avoid excessive brightness/blueness.
            var moonColor = new Color(
                comp.MinLevel.R,
                comp.MinLevel.G,
                comp.MaxLevel.B * 0.6f, // Reduced from full MaxLevel to 60%
                comp.MinLevel.A);

            var darkColor = Color.Black; // Total darkness
            var dayColor = comp.MaxLevel;
            
            // Warm color for Dawn/Sunset (Reddish). 
            // We derive it from DayColor but reduce Green and Blue.
            var warmColor = new Color(
                dayColor.R, 
                dayColor.G * 0.6f, 
                dayColor.B * 0.3f, 
                dayColor.A);

            // Calculate interpolation for the current time
            // We need a custom version of CalculateAdvancedSchedule that returns a Color
            return CalculateAdvancedColorSchedule(time, waveLength, moonColor, darkColor, warmColor, dayColor);
        }
        else
        {
            // Legacy behavior
            var red = MathF.Min(comp.ClipLevel.R,
                CalculateCurve(time,
                    waveLength,
                    MathF.Max(0f, comp.MaxLevel.R),
                    MathF.Max(0f, comp.MinLevel.R),
                    4f));

            var green = MathF.Min(comp.ClipLevel.G,
                CalculateCurve(time,
                    waveLength,
                    MathF.Max(0f, comp.MaxLevel.G),
                    MathF.Max(0f, comp.MinLevel.G),
                    10f));

            var blue = MathF.Min(comp.ClipLevel.B,
                CalculateCurve(time,
                    waveLength / 2f,
                    MathF.Max(0f, comp.MaxLevel.B),
                    MathF.Max(0f, comp.MinLevel.B),
                    2,
                    waveLength / 4f));

            return new Color(red, green, blue);
        }
    }

    /// <summary>
    /// Forge: Calculates the light level based on the specific 8-stage schedule.
    /// </summary>
    private static float CalculateAdvancedSchedule(float time, float waveLength, float maxLevel, float minLevel)
    {
        var normalizedTime = (time % waveLength) / waveLength;
        var hour = normalizedTime * 24f;

        // Define Levels
        // Forge: Boost moonlight level relative to minLevel to ensure it's visible.
        // Adjusted to 1.5x (was 2.0x) to prevent night from being too bright.
        float moonLevel = Math.Min(maxLevel * 0.5f, minLevel * 1.5f);
        float darkLevel = 0f; // Total darkness
        float dawnLevel = minLevel + (maxLevel - minLevel) * 0.5f; // 50% brightness for morning start
        float dayLevel = maxLevel;

        // Schedule:
        // 1. 00:00 - 02:00: Moonlight (Plateau)
        // 2. 02:00 - 04:00: Darkening (Moon -> Dark)
        // 3. 04:00 - 08:00: Dawn (Dark -> DawnLevel)
        // 4. 08:00 - 10:00: Morning (DawnLevel -> Day)
        // 5. 10:00 - 18:00: Day (Plateau)
        // 6. 18:00 - 21:00: Sunset Start (Day -> DawnLevel)
        // 7. 21:00 - 23:00: Sunset End (DawnLevel -> Moon)
        // 8. 23:00 - 00:00: Moonlight (Plateau)

        if (hour < 2f) // 00-02
        {
            return moonLevel;
        }
        else if (hour < 4f) // 02-04
        {
            return Interpolate(hour, 2f, 4f, moonLevel, darkLevel);
        }
        else if (hour < 8f) // 04-08
        {
            return Interpolate(hour, 4f, 8f, darkLevel, dawnLevel);
        }
        else if (hour < 10f) // 08-10
        {
            return Interpolate(hour, 8f, 10f, dawnLevel, dayLevel);
        }
        else if (hour < 18f) // 10-18
        {
            return dayLevel;
        }
        else if (hour < 21f) // 18-21
        {
            return Interpolate(hour, 18f, 21f, dayLevel, dawnLevel); // Using DawnLevel as Sunset mid-point
        }
        else if (hour < 23f) // 21-23
        {
            return Interpolate(hour, 21f, 23f, dawnLevel, moonLevel);
        }
        else // 23-24
        {
            return moonLevel;
        }
    }

    /// <summary>
    /// Forge: Calculates the color based on the specific 8-stage schedule.
    /// </summary>
    private static Color CalculateAdvancedColorSchedule(float time, float waveLength, Color moonColor, Color darkColor, Color warmColor, Color dayColor)
    {
        var normalizedTime = (time % waveLength) / waveLength;
        var hour = normalizedTime * 24f;

        // Schedule matches the Light Level schedule but interpolates Colors
        if (hour < 2f) // 00-02
        {
            return moonColor;
        }
        else if (hour < 4f) // 02-04
        {
            return InterpolateColor(hour, 2f, 4f, moonColor, darkColor);
        }
        else if (hour < 8f) // 04-08
        {
            return InterpolateColor(hour, 4f, 8f, darkColor, warmColor);
        }
        else if (hour < 10f) // 08-10
        {
            return InterpolateColor(hour, 8f, 10f, warmColor, dayColor);
        }
        else if (hour < 18f) // 10-18
        {
            return dayColor;
        }
        else if (hour < 21f) // 18-21
        {
            return InterpolateColor(hour, 18f, 21f, dayColor, warmColor);
        }
        else if (hour < 23f) // 21-23
        {
            return InterpolateColor(hour, 21f, 23f, warmColor, moonColor);
        }
        else // 23-24
        {
            return moonColor;
        }
    }

    private static float Interpolate(float current, float start, float end, float startVal, float endVal)
    {
        var progress = (current - start) / (end - start);
        // Hermite interpolation (smoothstep)
        var smoothProgress = progress * progress * (3f - 2f * progress);
        return startVal + (endVal - startVal) * smoothProgress;
    }

    private static Color InterpolateColor(float current, float start, float end, Color startCol, Color endCol)
    {
        var progress = (current - start) / (end - start);
        // Hermite interpolation (smoothstep)
        var smoothProgress = progress * progress * (3f - 2f * progress);
        
        return new Color(
            startCol.R + (endCol.R - startCol.R) * smoothProgress,
            startCol.G + (endCol.G - startCol.G) * smoothProgress,
            startCol.B + (endCol.B - startCol.B) * smoothProgress,
            startCol.A + (endCol.A - startCol.A) * smoothProgress
        );
    }

    /// <summary>
    /// Generates a sinusoidal curve as a function of x (time). The other parameters serve to adjust the behavior of the curve.
    /// </summary>
    /// <param name="x"> It corresponds to the independent variable of the function, which in the context of this algorithm is the current time. </param>
    /// <param name="waveLength"> It's the wavelength of the function, it can be said to be the total duration of the light cycle. </param>
    /// <param name="crest"> It's the maximum point of the function, where it will have its greatest value. </param>
    /// <param name="shift"> It's the vertical displacement of the function, in practice it corresponds to the minimum value of the function. </param>
    /// <param name="exponent"> It is the exponent of the sine, serves to "flatten" the function close to its minimum points and make it "steeper" close to its maximum. </param>
    /// <param name="phase"> It changes the phase of the wave, like a "horizontal shift". It is important to transform the sinusoidal function into cosine, when necessary. </param>
    /// <returns> The result of the function. </returns>
    public static float CalculateCurve(float x,
        float waveLength,
        float crest,
        float shift,
        float exponent,
        float phase = 0)
    {
        var sen = MathF.Pow(MathF.Sin((MathF.PI * (phase + x)) / waveLength), exponent);
        return (crest - shift) * sen + shift;
    }
}

/// <summary>
/// Raised when the offset on <see cref="LightCycleComponent"/> changes.
/// </summary>
[ByRefEvent]
public record struct LightCycleOffsetEvent(TimeSpan Offset)
{
    public readonly TimeSpan Offset = Offset;
}
