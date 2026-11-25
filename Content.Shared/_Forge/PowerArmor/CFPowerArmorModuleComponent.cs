using Robust.Shared.GameStates;

namespace Content.Shared._Forge.PowerArmor;

/// <summary>
///     Component for items that can be installed as Power Armor modules.
///     When installed, provides various upgrades and abilities.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(SharedCFPowerArmorSystem))]
public sealed partial class CFPowerArmorModuleComponent : Component
{
    /// <summary>
    ///     Time to install this module.
    /// </summary>
    [DataField]
    public float InstallDelay = 5f;

    /// <summary>
    ///     The Power Armor this module is currently installed in.
    /// </summary>
    [ViewVariables, AutoNetworkedField]
    public EntityUid? InstalledIn;
}
