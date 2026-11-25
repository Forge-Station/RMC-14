using Content.Shared._Forge.Experience;

namespace Content.Client._Forge.Experience;

/// <summary>
/// Client-side experience system.
/// Handles client-side feedback for level-ups.
/// </summary>
public sealed class CFExperienceSystem : CFSharedExperienceSystem
{
    public override void Initialize()
    {
        base.Initialize();

        // Subscribe to level-up events for client-side feedback
        SubscribeLocalEvent<CFLevelUpEvent>(OnLevelUp);
    }

    private void OnLevelUp(ref CFLevelUpEvent ev)
    {
        // TODO: Play level-up sound
        // TODO: Show popup notification
    }
}
