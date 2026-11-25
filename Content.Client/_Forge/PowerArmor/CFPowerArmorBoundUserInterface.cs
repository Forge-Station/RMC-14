using Content.Shared._Forge.PowerArmor;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Forge.PowerArmor;

[UsedImplicitly]
public sealed class CFPowerArmorBoundUserInterface : BoundUserInterface
{
    private CFPowerArmorMenu? _menu;

    public CFPowerArmorBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _menu = this.CreateWindow<CFPowerArmorMenu>();
        _menu.SetEntity(Owner);

        _menu.OnRemoveModulePressed += module =>
        {
            SendMessage(new CFPowerArmorRemoveModuleMessage(EntMan.GetNetEntity(module)));
        };
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is CFPowerArmorBoundUiState msg)
        {
            _menu?.UpdateState(msg);
        }
    }
}
