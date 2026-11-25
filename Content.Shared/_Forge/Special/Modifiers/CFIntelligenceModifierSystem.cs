using System;

namespace Content.Shared._Forge.Special.Modifiers;

/// <summary>
/// Handles Intelligence stat effects on XP gain, crafting speed, and blueprint work.
/// </summary>
public static class CFIntelligenceModifierSystem
{
    /// <summary>
    /// Gets XP multiplier based on Intelligence stat.
    /// INT 1 = 50%, INT 5 = 100%, INT 10 = 150%
    /// </summary>
    public static float GetXPMultiplier(int intelligence)
    {
        intelligence = Math.Clamp(intelligence, 1, 10);

        // INT 1-5: 0.5 → 1.0 (step 0.125 per point)
        // INT 5-10: 1.0 → 1.5 (step 0.1 per point)
        if (intelligence <= 5)
            return 0.5f + (intelligence - 1) * 0.125f;
        else
            return 1.0f + (intelligence - 5) * 0.1f;
    }

    /// <summary>
    /// Gets display string for XP multiplier.
    /// </summary>
    public static string GetXPMultiplierDisplay(int intelligence)
    {
        var mult = GetXPMultiplier(intelligence);
        return $"{mult * 100:F0}%";
    }

    /// <summary>
    /// Gets crafting/blueprint work speed multiplier based on Intelligence stat.
    /// INT 1 = 50% (2x slower), INT 5 = 100% (normal), INT 10 = 200% (2x faster)
    /// </summary>
    public static float GetCraftingSpeedMultiplier(int intelligence)
    {
        intelligence = Math.Clamp(intelligence, 1, 10);

        // INT 1-5: 0.5 → 1.0 (step 0.125 per point)
        // INT 5-10: 1.0 → 2.0 (step 0.2 per point)
        if (intelligence <= 5)
            return 0.5f + (intelligence - 1) * 0.125f;
        else
            return 1.0f + (intelligence - 5) * 0.2f;
    }

    /// <summary>
    /// Gets display string for crafting speed multiplier.
    /// </summary>
    public static string GetCraftingSpeedDisplay(int intelligence)
    {
        var mult = GetCraftingSpeedMultiplier(intelligence);
        return $"{mult * 100:F0}%";
    }
}
