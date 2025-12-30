using System.Linq;
using Content.Shared._Forge.Crafting.UI;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Client.UserInterface.XAML;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._Forge.Crafting.UI;

public sealed class CFBlueprintTableWindow : DefaultWindow
{
    private static readonly Color ActiveColor = Color.LimeGreen;

    [Dependency] private readonly IPrototypeManager _proto = null!;
    [Dependency] private readonly IEntityManager _entManager = null!;

    private readonly SpriteSystem _spriteSystem;
    private bool _isOperationInProgress;

    public event Action<CFBlueprintTableOperation>? OnSelectOperation;
    public event Action<CFBlueprintTableOperation>? OnExecuteOperation;
    public event Action<bool>? OnInsertRequest;
    public event Action<NetEntity, bool>? OnRemoveRequest;

    private readonly Button _insertSlotButton;
    private readonly Button _insertStorageButton;
    private readonly Button _removeSlotButton;
    private readonly TextureRect _slotItemView;
    private readonly BoxContainer _storageList;
    private readonly RichTextLabel _infoDetails;

    private string _slotItemName = string.Empty;

    private readonly Button _opRestore;
    private readonly Button _opCopy;
    private readonly Button _opStudy;
    private readonly Button _opRepair;

    private readonly BoxContainer _requirementsList;
    private readonly Label _toolsLabel;
    private readonly BoxContainer _toolsList;
    private readonly Button _executeButton;

    private CFBlueprintTableOperation _selectedOp = CFBlueprintTableOperation.Restore;
    private NetEntity? _slotEntity;

    public CFBlueprintTableWindow()
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);

        _spriteSystem = _entManager.System<SpriteSystem>();

        _insertSlotButton = FindControl<Button>("InsertSlotButton");
        _insertStorageButton = FindControl<Button>("InsertStorageButton");
        _removeSlotButton = FindControl<Button>("RemoveSlotButton");
        _slotItemView = FindControl<TextureRect>("SlotItemView");
        _storageList = FindControl<BoxContainer>("StorageList");

        _infoDetails = FindControl<RichTextLabel>("InfoDetails");

        _opRestore = FindControl<Button>("OpRestore");
        _opCopy = FindControl<Button>("OpCopy");
        _opStudy = FindControl<Button>("OpStudy");
        _opRepair = FindControl<Button>("OpRepair");

        _requirementsList = FindControl<BoxContainer>("RequirementsList");
        _toolsLabel = FindControl<Label>("ToolsLabel");
        _toolsList = FindControl<BoxContainer>("ToolsList");
        _executeButton = FindControl<Button>("ExecuteButton");

        _insertSlotButton.OnPressed += _ => OnInsertRequest?.Invoke(false);
        _insertStorageButton.OnPressed += _ => OnInsertRequest?.Invoke(true);
        _removeSlotButton.OnPressed += _ => OnRemoveSlotPressed();
        _opRestore.OnPressed += _ => SelectOperation(CFBlueprintTableOperation.Restore);
        _opCopy.OnPressed += _ => SelectOperation(CFBlueprintTableOperation.Copy);
        _opStudy.OnPressed += _ => SelectOperation(CFBlueprintTableOperation.Study);
        _opRepair.OnPressed += _ => SelectOperation(CFBlueprintTableOperation.Repair);
        _executeButton.OnPressed += _ => OnExecuteOperation?.Invoke(_selectedOp);
    }

    private void SelectOperation(CFBlueprintTableOperation op)
    {
        _selectedOp = op;
        OnSelectOperation?.Invoke(op);
    }

    public void UpdateState(CFBlueprintTableUiState state)
    {
        _selectedOp = state.SelectedOperation;
        _isOperationInProgress = state.IsOperationInProgress;
        UpdateOpButtons(state);
        UpdateSlot(state);
        UpdateStorage(state);
        UpdateInfo(state);
        UpdateRequirements(state);
    }

    private void UpdateOpButtons(CFBlueprintTableUiState state)
    {
        _opRestore.Pressed = _selectedOp == CFBlueprintTableOperation.Restore;
        _opCopy.Pressed = _selectedOp == CFBlueprintTableOperation.Copy;
        _opStudy.Pressed = _selectedOp == CFBlueprintTableOperation.Study;
        _opRepair.Pressed = _selectedOp == CFBlueprintTableOperation.Repair;

        _opRestore.Disabled = false;
        _opCopy.Disabled = false;
        _opStudy.Disabled = false;
        _opRepair.Disabled = false;

        _executeButton.Disabled = _isOperationInProgress || !state.OperationAvailability[_selectedOp];
        _executeButton.Modulate = _isOperationInProgress ? ActiveColor : Color.White;
    }

    private void UpdateSlot(CFBlueprintTableUiState state)
    {
        _slotEntity = state.SlotEntity;

        if (_slotEntity == null)
        {
            _slotItemView.Texture = null;
            _slotItemName = string.Empty;
            _removeSlotButton.Visible = false;
            return;
        }

        if (!_entManager.TryGetEntity(_slotEntity.Value, out var uid) || uid is not { } entity)
            return;

        _slotItemView.Texture = GetEntityIcon(entity);
        _slotItemName = _entManager.GetComponent<MetaDataComponent>(entity).EntityName;
        _removeSlotButton.Visible = true;
    }

    private Texture? GetEntityIcon(EntityUid uid)
    {
        if (_entManager.TryGetComponent<IconComponent>(uid, out var icon))
            return _spriteSystem.GetIcon(icon);

        if (_entManager.TryGetComponent<SpriteComponent>(uid, out var sprite))
            return sprite.Icon?.Default;

        return null;
    }

    private void OnRemoveSlotPressed()
    {
        if (_slotEntity == null)
            return;

        OnRemoveRequest?.Invoke(_slotEntity.Value, false);
    }

    private void UpdateStorage(CFBlueprintTableUiState state)
    {
        _storageList.RemoveAllChildren();
        foreach (var entry in state.StorageItems)
        {
            _storageList.AddChild(CreateStoredRow(entry));
        }
    }

    private BoxContainer CreateStoredRow(CFWorkbenchStoredEntry entry)
    {
        var row = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            Margin = new Thickness(0, 1, 0, 1),
            HorizontalExpand = true,
        };

        if (!string.IsNullOrEmpty(entry.PrototypeId) &&
            _proto.TryIndex<EntityPrototype>(entry.PrototypeId, out var proto))
        {
            var icon = new TextureRect
            {
                MinSize = new System.Numerics.Vector2(24, 24),
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                Texture = _spriteSystem.GetPrototypeIcon(proto).Default,
            };
            row.AddChild(icon);
        }

        var labelText = entry.Name;
        if (entry.StackCount > 0)
        {
            labelText += $" x{entry.StackCount}";
        }

        row.AddChild(new Label
        {
            Text = labelText,
            VerticalAlignment = VAlignment.Center,
            HorizontalExpand = true,
            Margin = new Thickness(4, 0, 4, 0),
        });

        var removeButton = new Button
        {
            Text = "X",
            MinWidth = 28,
            MinHeight = 24,
        };

        var storageEntity = entry.Entity; // Capture for lambda
        removeButton.OnPressed += _ => OnRemoveRequest?.Invoke(storageEntity, true);
        row.AddChild(removeButton);

        return row;
    }

    private void UpdateInfo(CFBlueprintTableUiState state)
    {
        var msg = new FormattedMessage();
        switch (state.SlotKind)
        {
            case CFBlueprintTableSlotKind.None:
                msg.AddMarkupOrThrow(Loc.GetString("cf-blueprint-table-condition-empty"));
                break;
            case CFBlueprintTableSlotKind.Blueprint:
            {
                if (!string.IsNullOrEmpty(_slotItemName))
                    msg.AddMarkupOrThrow(Loc.GetString("cf-blueprint-table-condition-item", ("name", _slotItemName)) + "\n");

                msg.AddMarkupOrThrow(Loc.GetString("cf-blueprint-table-condition-blueprint", ("recipe", state.BlueprintRecipeId)) + "\n");
                msg.AddMarkupOrThrow(Loc.GetString("cf-blueprint-table-condition-generation", ("gen", state.BlueprintGeneration)) + "\n");

                // Only show uses for limited blueprints (not infinite)
                var isInfinite = state.BlueprintMaxUses < 0;
                if (!isInfinite)
                {
                    msg.AddMarkupOrThrow(Loc.GetString("cf-blueprint-table-condition-uses",
                        ("remaining", state.BlueprintUsesRemaining.ToString()),
                        ("max", state.BlueprintMaxUses.ToString())) + "\n");

                    if (state.BlueprintUsesRemaining == 0)
                        msg.AddMarkupOrThrow(Loc.GetString("cf-blueprint-table-condition-faded"));
                }
                break;
            }
            case CFBlueprintTableSlotKind.Item:
            {
                if (!string.IsNullOrEmpty(_slotItemName))
                    msg.AddMarkupOrThrow(Loc.GetString("cf-blueprint-table-condition-item", ("name", _slotItemName)) + "\n");

                msg.AddMarkupOrThrow(Loc.GetString("cf-blueprint-table-condition-study-chance", ("chance", (int) (state.StudyChance * 100))));
                break;
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(state), state.SlotKind, null);
        }

        _infoDetails.SetMessage(msg);
    }

    private void UpdateRequirements(CFBlueprintTableUiState state)
    {
        _requirementsList.RemoveAllChildren();
        _toolsList.RemoveAllChildren();
        _toolsLabel.Visible = false;
        _toolsList.Visible = false;

        if (!_entManager.TryGetEntity(state.Table, out var tableUid) ||
            !_entManager.TryGetComponent<Content.Shared._Forge.Crafting.Components.CFBlueprintTableComponent>(tableUid, out var tableComp))
        {
            return;
        }

        var opProtoId = state.SelectedOperation switch
        {
            CFBlueprintTableOperation.Restore => tableComp.RestoreOperation,
            CFBlueprintTableOperation.Copy => tableComp.CopyOperation,
            CFBlueprintTableOperation.Study => tableComp.StudyOperation,
            CFBlueprintTableOperation.Repair => tableComp.RepairOperation,
            _ => tableComp.RestoreOperation,
        };

        if (!_proto.TryIndex(opProtoId, out var opProto))
        {
            return;
        }

        var requirements = opProto.Requirements;
        var progressByIndex = state.SelectedOperationRequirements.ToDictionary(p => p.RequirementIndex, p => p);

        foreach (var progress in state.SelectedOperationRequirements)
        {
            if (progress.RequirementIndex >= requirements.Count)
                continue;

            var req = requirements[progress.RequirementIndex];
            if (req.IsTool)
                continue;

            var row = new CFRequirementRow(req, progress);
            _requirementsList.AddChild(row);
        }

        var toolFound = false;
        for (var i = 0; i < requirements.Count; i++)
        {
            var req = requirements[i];
            if (!req.IsTool)
                continue;

            toolFound = true;
            var isMissing = progressByIndex.TryGetValue(i, out var reqProgress) &&
                            reqProgress.Available < reqProgress.Required;

            var iconColor = isMissing ? Color.Red : Color.LimeGreen;
            Texture? iconTexture = null;

            var entityProto = req.GetRequirementEntityView(_proto);
            if (entityProto != null)
            {
                iconTexture = _spriteSystem.GetPrototypeIcon(entityProto).Default;
            }

            if (iconTexture == null)
            {
                var specifier = req.GetRequirementTexture(_proto);
                if (specifier != null)
                {
                    iconTexture = _spriteSystem.Frame0(specifier);
                }
            }

            iconTexture ??= _spriteSystem.Frame0(
                new SpriteSpecifier.Texture(new ResPath("/Textures/Interface/Nano/placeholder.png")));

            var toolView = new TextureRect
            {
                MinSize = new System.Numerics.Vector2(32, 32),
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                Texture = iconTexture,
                ToolTip = req.GetRequirementTitle(_proto),
                Modulate = iconColor,
            };

            _toolsList.AddChild(toolView);
        }

        _toolsLabel.Visible = toolFound;
        _toolsList.Visible = toolFound;
    }
}
