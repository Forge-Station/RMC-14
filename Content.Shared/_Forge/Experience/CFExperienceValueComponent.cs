using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Experience;

/// <summary>
/// Defines XP reward value when this entity is killed.
/// Attached to NPCs, enemies, or any killable entity that should give XP.
/// </summary>
/// <remarks>
/// This component does NOT require CFExperienceComponent.
/// NPCs only need this component to define their XP reward.
/// Final XP = BaseXP × Level.
/// </remarks>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(CFSharedExperienceSystem))]
public sealed partial class CFExperienceValueComponent : Component
{
    /// <summary>
    /// Base XP value awarded on kill.
    /// Final XP = BaseXP × Level.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int BaseXP = 10;

    /// <summary>
    /// Effective level of this entity for XP scaling.
    /// Higher level targets give more XP.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int Level = 1;
}
