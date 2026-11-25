using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Experience;

/// <summary>
/// Tracks player character XP, level, and skill points.
/// Attached to player mobs. NPCs do not need this component.
/// </summary>
/// <remarks>
/// Starting level is 0. First achievable level through XP is level 1.
/// XP does not persist between rounds.
/// </remarks>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(CFSharedExperienceSystem))]
public sealed partial class CFExperienceComponent : Component
{
    /// <summary>
    /// Current XP accumulated towards the next level.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int CurrentXP;

    /// <summary>
    /// Current character level (starts at 0).
    /// </summary>
    [DataField, AutoNetworkedField]
    public int Level;

    /// <summary>
    /// Total lifetime kills (for statistics).
    /// Continues counting even at max level.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int TotalKills;

    /// <summary>
    /// Skill points available to spend.
    /// Incremented on level-up, decremented when skills are purchased.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int AvailableSkillPoints;

    /// <summary>
    /// Prototype ID for level progression table.
    /// </summary>
    [DataField]
    public ProtoId<CFLevelProgressionPrototype> ProgressionId = "CFDefaultProgression";
}
