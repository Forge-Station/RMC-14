using Content.Shared.Actions;
using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.PowerArmor;

#region Visual Enums

[Serializable, NetSerializable]
public enum CFPowerArmorVisuals : byte
{
    Open,
    Broken,
    HelmetOff,
    Light
}

[Serializable, NetSerializable]
public enum CFPowerArmorVisualLayers : byte
{
    Base,
    Light
}

#endregion

#region Entity Events

/// <summary>
///     Raised on the pilot when they enter Power Armor.
/// </summary>
[ByRefEvent]
public readonly record struct CFPowerArmorEnteredEvent(EntityUid PowerArmor);

/// <summary>
///     Raised on the pilot when they exit Power Armor.
/// </summary>
[ByRefEvent]
public readonly record struct CFPowerArmorExitedEvent(EntityUid PowerArmor);

/// <summary>
///     Raised on Power Armor when a pilot enters.
/// </summary>
[ByRefEvent]
public readonly record struct CFPowerArmorPilotInsertedEvent(EntityUid Pilot);

/// <summary>
///     Raised on Power Armor when a pilot exits.
/// </summary>
[ByRefEvent]
public readonly record struct CFPowerArmorPilotEjectedEvent(EntityUid Pilot);

#endregion

#region Action Events

/// <summary>
///     Action event for toggling Power Armor hatch open/closed from inside.
/// </summary>
public sealed partial class CFPowerArmorToggleHatchActionEvent : InstantActionEvent;

/// <summary>
///     Action event for exiting Power Armor.
/// </summary>
public sealed partial class CFPowerArmorExitActionEvent : InstantActionEvent;

/// <summary>
///     Action event for opening the Power Armor inventory.
/// </summary>
public sealed partial class CFPowerArmorInventoryActionEvent : InstantActionEvent;

/// <summary>
///     Action event for toggling the flashlight.
/// </summary>
public sealed partial class CFPowerArmorToggleLightActionEvent : InstantActionEvent;

#endregion

#region DoAfter Events

/// <summary>
///     DoAfter event for opening Power Armor from outside.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFPowerArmorOpenDoAfterEvent : SimpleDoAfterEvent;

/// <summary>
///     DoAfter event for entering Power Armor.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFPowerArmorEntryDoAfterEvent : SimpleDoAfterEvent;

/// <summary>
///     DoAfter event for exiting Power Armor.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFPowerArmorExitDoAfterEvent : SimpleDoAfterEvent;

/// <summary>
///     DoAfter event for removing battery with key tool.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFPowerArmorRemoveBatteryKeyDoAfterEvent : SimpleDoAfterEvent;

/// <summary>
///     DoAfter event for removing battery with crowbar.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFPowerArmorRemoveBatteryCrowbarDoAfterEvent : SimpleDoAfterEvent;

/// <summary>
///     DoAfter event for installing a module.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFPowerArmorInstallModuleDoAfterEvent : SimpleDoAfterEvent;

/// <summary>
///     DoAfter event for forcibly opening occupied Power Armor from outside.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFPowerArmorForceOpenDoAfterEvent : SimpleDoAfterEvent;

/// <summary>
///     DoAfter event for extracting pilot from Power Armor.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CFPowerArmorExtractPilotDoAfterEvent : SimpleDoAfterEvent;

#endregion

#region UI Messages

[Serializable, NetSerializable]
public enum CFPowerArmorUiKey : byte
{
    Key
}

[Serializable, NetSerializable]
public sealed class CFPowerArmorBoundUiState : BoundUserInterfaceState
{
    public float Energy;
    public float MaxEnergy;
    public int ModuleCount;
    public int MaxModules;
    public List<NetEntity> Modules;

    public CFPowerArmorBoundUiState(float energy, float maxEnergy, int moduleCount, int maxModules, List<NetEntity> modules)
    {
        Energy = energy;
        MaxEnergy = maxEnergy;
        ModuleCount = moduleCount;
        MaxModules = maxModules;
        Modules = modules;
    }
}

[Serializable, NetSerializable]
public sealed class CFPowerArmorRemoveModuleMessage : BoundUserInterfaceMessage
{
    public NetEntity Module;

    public CFPowerArmorRemoveModuleMessage(NetEntity module)
    {
        Module = module;
    }
}

#endregion
