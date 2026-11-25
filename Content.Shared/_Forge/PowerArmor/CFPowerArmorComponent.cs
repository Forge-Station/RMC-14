using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.Containers;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.PowerArmor;

/// <summary>
///     Main component for Power Armor - a mech-like wearable suit with battery power,
///     module slots, and virtual hands for the pilot.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(SharedCFPowerArmorSystem))]
public sealed partial class CFPowerArmorComponent : Component
{
    #region State

    /// <summary>
    ///     Whether the armor is currently open (can be entered).
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool IsOpen;

    /// <summary>
    ///     Whether the armor has been destroyed and is no longer functional.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool IsBroken;

    /// <summary>
    ///     Whether the helmet is currently removed (cosmetic).
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool HelmetOff;

    /// <summary>
    ///     Whether the flashlight is currently enabled by the pilot.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool LightEnabled;

    #endregion

    #region Energy

    /// <summary>
    ///     Current energy level, derived from battery.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public float Energy;

    /// <summary>
    ///     Maximum energy capacity, derived from battery.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float MaxEnergy;

    /// <summary>
    ///     Energy consumed per second while armor is active (has pilot).
    /// </summary>
    [DataField]
    public float IdleEnergyDrain = 1f;

    /// <summary>
    ///     Energy consumed per tile moved.
    /// </summary>
    [DataField]
    public float MovementEnergyDrain = 0.5f;

    /// <summary>
    ///     Additional energy drain per second when flashlight is on.
    /// </summary>
    [DataField]
    public float LightEnergyDrain = 0.5f;

    /// <summary>
    ///     Energy consumed when prying a door or container.
    /// </summary>
    [DataField]
    public float PryEnergyDrain = 5f;

    /// <summary>
    ///     Speed multiplier at full battery (1.0 = normal speed).
    /// </summary>
    [DataField]
    public float FullPowerSpeedMultiplier = 1.0f;

    /// <summary>
    ///     Speed multiplier when battery is empty (0 = cannot move).
    /// </summary>
    [DataField]
    public float EmptyPowerSpeedMultiplier = 0f;

    /// <summary>
    ///     Battery percentage below which speed starts degrading (0-1).
    /// </summary>
    [DataField]
    public float SpeedDegradeThreshold = 0.25f;

    #endregion

    #region Pilot Storage

    /// <summary>
    ///     Container slot for storing the pilot's body (hidden).
    ///     When using mind transfer, the pilot's body is stored here while
    ///     their mind controls the armor.
    /// </summary>
    [ViewVariables]
    public ContainerSlot PilotSlot = default!;

    [ViewVariables]
    public readonly string PilotSlotId = "cf-power-armor-pilot";

    /// <summary>
    ///     Reference to the pilot's body stored inside the armor.
    ///     This is separate from PilotSlot.ContainedEntity for clarity.
    /// </summary>
    [ViewVariables, AutoNetworkedField]
    public EntityUid? StoredPilotBody;

    /// <summary>
    ///     The pilot's original character name (for restoration on exit).
    /// </summary>
    [DataField, AutoNetworkedField]
    public string? OriginalPilotName;

    /// <summary>
    ///     The armor's original name (restored when pilot exits).
    /// </summary>
    [DataField, AutoNetworkedField]
    public string? OriginalArmorName;

    /// <summary>
    ///     Convenience property to check if the armor has a pilot inside.
    /// </summary>
    [ViewVariables]
    public bool HasPilot => StoredPilotBody != null;

    #endregion

    #region Containers

    [ViewVariables]
    public ContainerSlot BatterySlot = default!;

    [ViewVariables]
    public readonly string BatterySlotId = "cf-power-armor-battery";

    [ViewVariables]
    public Container ModuleContainer = default!;

    [ViewVariables]
    public readonly string ModuleContainerId = "cf-power-armor-modules";

    #endregion

    #region Modules

    /// <summary>
    ///     Maximum number of modules that can be installed.
    /// </summary>
    [DataField]
    public int MaxModules = 3;

    /// <summary>
    ///     Whitelist for allowed module types.
    /// </summary>
    [DataField]
    public EntityWhitelist? ModuleWhitelist;

    #endregion

    #region Battery Whitelists

    /// <summary>
    ///     Whitelist for batteries that can be inserted.
    /// </summary>
    [DataField]
    public EntityWhitelist? BatteryWhitelist;

    /// <summary>
    ///     Whitelist for pilots that can enter.
    /// </summary>
    [DataField]
    public EntityWhitelist? PilotWhitelist;

    #endregion

    #region Timing

    /// <summary>
    ///     Time to open the armor from outside (when empty).
    /// </summary>
    [DataField]
    public float OpenDelay = 3f;

    /// <summary>
    ///     Time to forcibly open the armor from outside (when occupied).
    /// </summary>
    [DataField]
    public float ForceOpenDelay = 8f;

    /// <summary>
    ///     Time to enter after armor is opened.
    /// </summary>
    [DataField]
    public float EntryDelay = 3f;

    /// <summary>
    ///     Time to exit the armor (after opening from inside).
    /// </summary>
    [DataField]
    public float ExitDelay = 2f;

    /// <summary>
    ///     Time to extract pilot from armor (from outside).
    /// </summary>
    [DataField]
    public float ExtractPilotDelay = 5f;

    /// <summary>
    ///     Time to remove battery with the special key tool.
    /// </summary>
    [DataField]
    public float BatteryRemovalKeyDelay = 3f;

    /// <summary>
    ///     Time to remove battery with a crowbar.
    /// </summary>
    [DataField]
    public float BatteryRemovalCrowbarDelay = 20f;

    #endregion

    #region Actions

    [DataField]
    public EntProtoId ActionToggleHatch = "CFActionPowerArmorToggleHatch";

    [DataField]
    public EntProtoId ActionExit = "CFActionPowerArmorExit";

    [DataField]
    public EntProtoId ActionInventory = "CFActionPowerArmorInventory";

    public EntityUid? ActionToggleHatchEntity;

    public EntityUid? ActionExitEntity;

    public EntityUid? ActionInventoryEntity;

    /// <summary>
    ///     Reference to the SPECIAL action granted to the armor when pilot enters.
    ///     Null if pilot doesn't have CFSpecialComponent.
    ///     This allows the pilot to access their SPECIAL stats menu while controlling the armor.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid? SpecialAction;

    [DataField]
    public EntProtoId ActionToggleLight = "CFActionPowerArmorToggleLight";

    /// <summary>
    ///     Reference to the toggle light action entity.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid? ToggleLightAction;

    #endregion

    #region Visual States

    [DataField]
    public string? BaseState = "patest-closed";

    [DataField]
    public string? OpenState = "patest-open";

    [DataField]
    public string? ClosedHelmetOffState = "patest-closed-helmetoff";

    [DataField]
    public string? OpenHelmetOffState = "patest-open-helmetoff";

    [DataField]
    public string? BrokenState = "patest-destroyed";

    [DataField]
    public string? LightState = "patest-lighton";

    #endregion

    #region Sounds

    [DataField]
    public SoundSpecifier? OpenSound = new SoundPathSpecifier("/Audio/Machines/airlock_open.ogg");

    [DataField]
    public SoundSpecifier? CloseSound = new SoundPathSpecifier("/Audio/Machines/airlock_close.ogg");

    [DataField]
    public SoundSpecifier? EntrySound = new SoundPathSpecifier("/Audio/Mecha/sound_mecha_hydraulic.ogg");

    [DataField]
    public SoundSpecifier? ExitSound = new SoundPathSpecifier("/Audio/Mecha/sound_mecha_hydraulic.ogg");

    [DataField]
    public SoundSpecifier? LowPowerSound = new SoundPathSpecifier("/Audio/Machines/machine_switch.ogg");

    [DataField]
    public SoundSpecifier? LightOnSound = new SoundPathSpecifier("/Audio/_RMC14/Machines/suitlight_on.ogg");

    [DataField]
    public SoundSpecifier? LightOffSound = new SoundPathSpecifier("/Audio/_RMC14/Handling/suitlight_crank.ogg");

    #endregion

    #region Runtime State

    /// <summary>
    ///     Whether a low power warning has been played this cycle.
    /// </summary>
    [DataField]
    public bool LowPowerWarningPlayed;

    #endregion
}
