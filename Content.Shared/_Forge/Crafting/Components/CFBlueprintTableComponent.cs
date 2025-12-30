using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Crafting.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CFBlueprintTableComponent : Component
{
    [DataField]
    public string SlotContainerId = "cf_blueprint_table_slot";

    [DataField]
    public string StorageContainerId = "cf_blueprint_table_storage";

    [DataField]
    public EntityWhitelist? StorageWhitelist;

    [DataField]
    public float CraftSpeed = 1f;

    [DataField]
    public SoundSpecifier? OperationSound;

    [DataField, AutoNetworkedField]
    public ProtoId<CFBlueprintOperationPrototype> RestoreOperation = "CFBlueprintRestore";

    [DataField, AutoNetworkedField]
    public ProtoId<CFBlueprintOperationPrototype> CopyOperation = "CFBlueprintCopy";

    [DataField, AutoNetworkedField]
    public ProtoId<CFBlueprintOperationPrototype> StudyOperation = "CFBlueprintStudy";

    [DataField, AutoNetworkedField]
    public ProtoId<CFBlueprintOperationPrototype> RepairOperation = "CFBlueprintRepair";

    [DataField]
    public float StudyBaseChance = 0.5f;

    [DataField, AutoNetworkedField]
    public UI.CFBlueprintTableOperation SelectedOperation = UI.CFBlueprintTableOperation.Restore;

    [DataField, AutoNetworkedField]
    public EntityUid? ActiveUser;
}
