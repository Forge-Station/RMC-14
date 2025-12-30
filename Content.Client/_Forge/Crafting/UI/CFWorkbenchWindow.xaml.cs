using System.Linq;
using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared._Forge.Crafting.UI;
using Content.Shared._Forge.Crafting.Requirements;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Client.UserInterface.XAML;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._Forge.Crafting.UI;

public sealed class CFWorkbenchWindow : DefaultWindow
{
    private const int AllCategoryId = -1;
    private static readonly Color ActiveColor = Color.LimeGreen;

    [Dependency] private readonly IPrototypeManager _proto = null!;
    [Dependency] private readonly IEntityManager _entManager = null!;
    [Dependency] private readonly IPlayerManager _player = null!;

    private readonly SpriteSystem _spriteSystem;
    private bool _isOperationInProgress;

    public event Action<CFWorkbenchRecipeEntry>? OnCraftRequest;
    public event Action<ProtoId<CFCraftingPrototype>>? OnSelectRecipeRequest;
    public event Action<CFWorkbenchDisassembleEntry>? OnDisassembleRequest;
    public event Action<bool>? OnInsertRequest;
    public event Action<NetEntity, bool>? OnRemoveRequest;

    private CFWorkbenchUiState? _cachedState;
    private CFWorkbenchRecipeEntry? _selectedRecipe;
    private CFWorkbenchDisassembleEntry? _selectedDisassemble;

    private readonly Dictionary<int, LocId> _categoryIndexes = new();
    private string _searchFilter = string.Empty;
    private bool _isCraftTab = true;
    private readonly Button _tabCraft;
    private readonly Button _tabDisassemble;
    private readonly LineEdit _searchBar;
    private readonly OptionButton _categoryFilter;
    private readonly Button _craftButton;
    private readonly BoxContainer _recipeList;
    private readonly BoxContainer _requirementsList;
    private readonly BoxContainer _toolsList;
    private readonly BoxContainer _conditionsList;
    private readonly Label _toolsLabel;
    private readonly Label _conditionsLabel;
    private readonly TextureRect _itemView;
    private readonly Label _itemName;
    private readonly RichTextLabel _itemDescription;
    private readonly RichTextLabel _accessWarning;
    private readonly RichTextLabel _blueprintUses;
    private readonly Button _insertStorageButton;
    private readonly Button _insertRecipeButton;
    private readonly BoxContainer _storageList;
    private readonly BoxContainer _recipeBookList;
    private List<CFWorkbenchStoredEntry> _storageItems = new();
    private List<CFWorkbenchStoredEntry> _recipeItems = new();

    private readonly Dictionary<ProtoId<CFCraftingPrototype>, CFRecipeCard> _recipeCardCache = new();
    private readonly Dictionary<NetEntity, CFDisassembleCard> _disassembleCardCache = new();
    private readonly Dictionary<NetEntity, CFStoredItemRow> _storageRowCache = new();
    private readonly Dictionary<NetEntity, CFStoredItemRow> _recipeRowCache = new();

    public CFWorkbenchWindow()
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);

        _spriteSystem = _entManager.System<SpriteSystem>();

        _tabCraft = FindControl<Button>("TabCraft");
        _tabDisassemble = FindControl<Button>("TabDisassemble");
        _searchBar = FindControl<LineEdit>("SearchBar");
        _categoryFilter = FindControl<OptionButton>("CategoryFilter");
        _craftButton = FindControl<Button>("CraftButton");
        _recipeList = FindControl<BoxContainer>("RecipeList");
        _requirementsList = FindControl<BoxContainer>("RequirementsList");
        _toolsList = FindControl<BoxContainer>("ToolsList");
        _toolsLabel = FindControl<Label>("ToolsLabel");
        _conditionsList = FindControl<BoxContainer>("ConditionsList");
        _conditionsLabel = FindControl<Label>("ConditionsLabel");
        _itemView = FindControl<TextureRect>("ItemView");
        _itemName = FindControl<Label>("ItemName");
        _itemDescription = FindControl<RichTextLabel>("ItemDescription");
        _accessWarning = FindControl<RichTextLabel>("AccessWarning");
        _blueprintUses = FindControl<RichTextLabel>("BlueprintUses");
        _insertStorageButton = FindControl<Button>("InsertStorageButton");
        _insertRecipeButton = FindControl<Button>("InsertRecipeButton");
        _storageList = FindControl<BoxContainer>("StorageList");
        _recipeBookList = FindControl<BoxContainer>("RecipeBookList");

        _tabCraft.OnPressed += _ => SwitchToCraftTab();
        _tabDisassemble.OnPressed += _ => SwitchToDisassembleTab();
        _searchBar.OnTextChanged += OnSearchChanged;
        _categoryFilter.OnItemSelected += OnCategorySelected;
        _craftButton.OnPressed += OnCraftPressed;
        _insertStorageButton.OnPressed += _ => OnInsertRequest?.Invoke(false);
        _insertRecipeButton.OnPressed += _ => OnInsertRequest?.Invoke(true);
    }

    public void SetWorkbenchName(string name)
    {
        Title = name;
    }

    public void UpdateState(CFWorkbenchUiState state)
    {
        _cachedState = state;
        _isOperationInProgress = state.IsOperationInProgress;
        _craftButton.Modulate = _isOperationInProgress ? ActiveColor : Color.White;
        _storageItems = state.StorageItems;
        _recipeItems = state.RecipeItems;
        UpdateCategoryFilter();
        SyncRecipeCards();
        ApplyRecipeFilter();
        UpdateSelectedRecipeDetails();
        SyncContainers();
    }

    private void SwitchToCraftTab()
    {
        _isCraftTab = true;
        _selectedRecipe = null;
        _selectedDisassemble = null;
        _tabCraft.Pressed = true;
        _tabDisassemble.Pressed = false;
        _craftButton.Text = Loc.GetString("cf-craft-button");
        ApplyRecipeFilter();
        UpdateSelectedRecipeDetails();
    }

    private void SwitchToDisassembleTab()
    {
        _isCraftTab = false;
        _selectedRecipe = null;
        _selectedDisassemble = null;
        _tabCraft.Pressed = false;
        _tabDisassemble.Pressed = true;
        _craftButton.Text = Loc.GetString("cf-disassemble-button");
        ApplyRecipeFilter();
        UpdateSelectedRecipeDetails();
    }

    private void OnSearchChanged(LineEdit.LineEditEventArgs args)
    {
        _searchFilter = _searchBar.Text.Trim();
        ApplyRecipeFilter();  // Только visibility, без пересоздания карточек!
        UpdateSelectedRecipeDetails();
    }

    private void OnCategorySelected(OptionButton.ItemSelectedEventArgs args)
    {
        _categoryFilter.SelectId(args.Id);
        ApplyRecipeFilter();  // Только visibility, без пересоздания карточек!
        UpdateSelectedRecipeDetails();
    }

    private void OnCraftPressed(BaseButton.ButtonEventArgs args)
    {
        if (_isCraftTab && _selectedRecipe.HasValue)
        {
            OnCraftRequest?.Invoke(_selectedRecipe.Value);
        }
        else if (!_isCraftTab && _selectedDisassemble.HasValue)
        {
            OnDisassembleRequest?.Invoke(_selectedDisassemble.Value);
        }
    }

    private void UpdateCategoryFilter()
    {
        LocId? lastSelectedCategory = null;
        if (_categoryFilter.SelectedId != AllCategoryId &&
            _categoryIndexes.TryGetValue(_categoryFilter.SelectedId, out var name))
        {
            lastSelectedCategory = name;
        }

        _categoryIndexes.Clear();
        _categoryFilter.Clear();
        _categoryFilter.AddItem(Loc.GetString("cf-category-all"), AllCategoryId);

        if (_cachedState == null)
            return;

        var categories = new HashSet<ProtoId<CFRecipeCategoryPrototype>>();

        foreach (var entry in _cachedState.Recipes)
        {
            if (!_proto.TryIndex(entry.ProtoId, out var recipe))
                continue;

            if (recipe.Category.HasValue)
                categories.Add(recipe.Category.Value);
        }

        var sortedCategories = categories
            .Select(c => _proto.TryIndex(c, out var cat) ? cat : null)
            .Where(c => c != null)
            .OrderByDescending(c => c!.Priority)
            .ToList();

        var index = 0;
        var idToSelect = AllCategoryId;

        foreach (var category in sortedCategories)
        {
            if (category == null)
                continue;

            _categoryFilter.AddItem(Loc.GetString(category.Name), index);
            _categoryIndexes[index] = category.Name;

            if (lastSelectedCategory != null && category.Name == lastSelectedCategory)
            {
                idToSelect = index;
            }

            index++;
        }

        _categoryFilter.SelectId(idToSelect);
    }

    private void SyncRecipeCards()
    {
        if (_cachedState == null)
            return;

        var currentRecipeIds = new HashSet<ProtoId<CFCraftingPrototype>>();
        foreach (var entry in _cachedState.Recipes)
        {
            currentRecipeIds.Add(entry.ProtoId);

            if (_recipeCardCache.TryGetValue(entry.ProtoId, out var existingCard))
            {
                existingCard.UpdateEntry(entry);
            }
            else
            {
                if (!_proto.TryIndex(entry.ProtoId, out var recipe))
                    continue;

                var card = new CFRecipeCard(entry, recipe);
                card.OnSelected += SelectRecipe;
                _recipeCardCache[entry.ProtoId] = card;
                _recipeList.AddChild(card);
            }
        }

        foreach (var protoId in _recipeCardCache.Keys.ToArray())
        {
            if (!currentRecipeIds.Contains(protoId))
            {
                _recipeCardCache[protoId].Orphan();
                _recipeCardCache.Remove(protoId);
            }
        }

        foreach (var card in _disassembleCardCache.Values)
        {
            card.Orphan();
        }
        _disassembleCardCache.Clear();

        foreach (var entry in _cachedState.DisassembleItems)
        {
            var card = new CFDisassembleCard(entry);
            card.OnSelected += SelectDisassemble;
            _disassembleCardCache[entry.Entity] = card;
            _recipeList.AddChild(card);
        }
    }

    private void ApplyRecipeFilter()
    {
        var selectionVisible = false;

        foreach (var (protoId, card) in _recipeCardCache)
        {
            var visible = _isCraftTab;

            if (visible)
            {
                if (!string.IsNullOrEmpty(_searchFilter))
                {
                    visible = card.ResultName.Contains(_searchFilter, StringComparison.OrdinalIgnoreCase);
                }

                if (visible && _categoryFilter.SelectedId != AllCategoryId &&
                    _categoryIndexes.TryGetValue(_categoryFilter.SelectedId, out var selectedCategory))
                {
                    if (!card.Category.HasValue)
                    {
                        visible = false;
                    }
                    else if (_proto.TryIndex(card.Category.Value, out var cat))
                    {
                        visible = cat.Name == selectedCategory;
                    }
                    else
                    {
                        visible = false;
                    }
                }
            }

            card.Visible = visible;

            if (visible && _selectedRecipe.HasValue && protoId == _selectedRecipe.Value.ProtoId)
                selectionVisible = true;
        }

        foreach (var (_, card) in _disassembleCardCache)
        {
            var visible = !_isCraftTab;

            if (visible && !string.IsNullOrEmpty(_searchFilter))
            {
                visible = card.EntryName.Contains(_searchFilter, StringComparison.OrdinalIgnoreCase);
            }

            card.Visible = visible;

            if (visible && _selectedDisassemble.HasValue && card.EntryEntity == _selectedDisassemble.Value.Entity)
                selectionVisible = true;
        }

        if (!selectionVisible)
        {
            _selectedRecipe = null;
            _selectedDisassemble = null;
        }
    }

    private void SelectRecipe(CFWorkbenchRecipeEntry entry)
    {
        _selectedRecipe = entry;
        _selectedDisassemble = null;
        OnSelectRecipeRequest?.Invoke(entry.ProtoId);
        UpdateSelectedRecipeDetails();
    }

    private void SelectDisassemble(CFWorkbenchDisassembleEntry entry)
    {
        _selectedDisassemble = entry;
        _selectedRecipe = null;
        UpdateSelectedRecipeDetails();
    }

    private void UpdateSelectedRecipeDetails()
    {
        _requirementsList.RemoveAllChildren();
        _toolsList.RemoveAllChildren();
        _toolsLabel.Visible = false;
        _toolsList.Visible = false;
        _conditionsList.RemoveAllChildren();
        _conditionsLabel.Visible = false;
        _conditionsList.Visible = false;

        if (_isCraftTab && _selectedRecipe.HasValue)
        {
            ShowCraftRecipeDetails(_selectedRecipe.Value);
        }
        else if (!_isCraftTab && _selectedDisassemble.HasValue)
        {
            ShowDisassembleDetails(_selectedDisassemble.Value);
        }
        else
        {
            ClearDetails();
        }
    }

    private void ShowCraftRecipeDetails(CFWorkbenchRecipeEntry entry)
    {
        if (!_proto.TryIndex(entry.ProtoId, out var recipe) ||
            !_proto.TryIndex(recipe.Result, out var resultProto))
        {
            ClearDetails();
            return;
        }

        _itemView.Texture = _spriteSystem.GetPrototypeIcon(resultProto).Default;
        _itemName.Text = resultProto.Name + (recipe.ResultCount > 1 ? $" x{recipe.ResultCount}" : string.Empty);
        _itemDescription.SetMessage(resultProto.Description);

        UpdateAccessWarning(entry.ProtoId, recipe);
        UpdateBlueprintUses(entry.ProtoId);

        if (_cachedState?.SelectedRecipeId != entry.ProtoId)
        {
            _requirementsList.AddChild(new Label
            {
                Text = Loc.GetString("cf-recipe-analyzing"),
                StyleClasses = { "LabelSubText" }
            });

            _craftButton.Disabled = _isOperationInProgress || !entry.Craftable;
            return;
        }

        var progress = _cachedState.SelectedRecipeRequirementProgress;

        var progressByIndex = progress.ToDictionary(s => s.RequirementIndex, s => s);

        for (var i = 0; i < recipe.Requirements.Count; i++)
        {
            var req = recipe.Requirements[i];
            if (req.IsTool)
                continue;

            progressByIndex.TryGetValue(i, out var reqProgress);
            var row = new CFRequirementRow(req, reqProgress);
            _requirementsList.AddChild(row);
        }

        var toolFound = false;
        foreach (var (req, index) in recipe.Requirements.Select((r, idx) => (r, idx)))
        {
            if (!req.IsTool)
                continue;

            toolFound = true;
            var isMissing = progressByIndex.TryGetValue(index, out var reqProgress) &&
                            reqProgress.Available < reqProgress.Required;

            var iconColor = isMissing ? Color.Red : Color.LimeGreen;
            Texture? iconTexture = null;

            if (req is CFToolRequirement toolReq && _proto.TryIndex(toolReq.ToolProtoId, out var toolProto))
            {
                iconTexture = _spriteSystem.GetPrototypeIcon(toolProto).Default;
            }

            iconTexture ??= _spriteSystem.Frame0(
                new SpriteSpecifier.Texture(new ResPath("/Textures/Interface/Nano/placeholder.png")));

            var toolView = new TextureRect
            {
                MinSize = new System.Numerics.Vector2(32, 32),
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                Texture = iconTexture,
                ToolTip = req.GetRequirementTitle(_proto),
                Modulate = iconColor
            };

            _toolsList.AddChild(toolView);
        }

        if (toolFound)
        {
            _toolsLabel.Visible = true;
            _toolsList.Visible = true;
        }

        PopulateConditions(entry.ProtoId, recipe);

        _craftButton.Disabled = _isOperationInProgress || !entry.Craftable;
    }

    private void UpdateBlueprintUses(ProtoId<CFCraftingPrototype> recipeId)
    {
        _blueprintUses.SetMessage(string.Empty);
        _blueprintUses.Visible = false;

        if (_cachedState?.SelectedRecipeId != recipeId)
            return;

        var found = false;
        var remaining = 0;
        var max = 0;

        foreach (var entry in _recipeItems)
        {
            if (entry.BlueprintRecipeId != recipeId.Id)
                continue;

            remaining = entry.BlueprintUsesRemaining;
            max = entry.BlueprintMaxUses;
            found = true;
            break;
        }

        if (!found)
            return;

        var isInfinite = remaining < 0 || max < 0;
        if (isInfinite)
        {
            _blueprintUses.Visible = false;
            return;
        }

        var msg = new FormattedMessage();
        msg.AddMarkupOrThrow(Loc.GetString("cf-blueprint-uses", ("remaining", remaining.ToString()), ("max", max.ToString())));

        if (remaining <= 0)
        {
            msg.PushNewline();
            msg.AddMarkupOrThrow(Loc.GetString("cf-blueprint-status-faded"));
        }

        _blueprintUses.Visible = true;
        _blueprintUses.SetMessage(msg);
    }

    private void PopulateConditions(ProtoId<CFCraftingPrototype> recipeId, CFCraftingPrototype recipe)
    {
        _conditionsList.RemoveAllChildren();
        _conditionsLabel.Visible = false;
        _conditionsList.Visible = false;

        if (recipe.Conditions.Count == 0)
            return;

        if (_cachedState == null ||
            _cachedState.SelectedRecipeId != recipeId ||
            !_entManager.TryGetEntity(_cachedState.WorkbenchEntity, out var workbenchUid) ||
            workbenchUid is not { } workbench ||
            _player.LocalEntity is not { } user)
        {
            return;
        }

        _conditionsLabel.Visible = true;
        _conditionsList.Visible = true;

        foreach (var condition in recipe.Conditions)
        {
            var title = condition.GetConditionTitle(_entManager, _proto, workbench, user);
            if (string.IsNullOrWhiteSpace(title))
                title = Loc.GetString("cf-condition-unknown");

            var description = condition.GetConditionDescription(_entManager, _proto, workbench, user);
            var met = condition.CheckCondition(_entManager, _proto, workbench, user);

            var titleLabel = new Label
            {
                Text = title,
                Modulate = met ? Color.LimeGreen : Color.Orange
            };

            _conditionsList.AddChild(titleLabel);

            if (!string.IsNullOrWhiteSpace(description))
            {
                _conditionsList.AddChild(new Label
                {
                    Text = $"  {description}",
                    StyleClasses = { "LabelSubText" }
                });
            }
        }
    }

    private void UpdateAccessWarning(ProtoId<CFCraftingPrototype> recipeId, CFCraftingPrototype recipe)
    {
        _accessWarning.SetMessage(string.Empty);
        _accessWarning.Visible = false;

        if (_cachedState?.SelectedRecipeId != recipeId)
            return;

        var blockers = _cachedState.SelectedRecipeAccessBlockers;
        if (blockers == CFRecipeAccessBlockers.None)
            return;

        var msg = new FormattedMessage();
        var hasLine = false;

        void AddLine(string line)
        {
            if (hasLine)
                msg.PushNewline();

            msg.AddMarkupOrThrow(line);
            hasLine = true;
        }

        if ((blockers & CFRecipeAccessBlockers.Incapacitated) != 0)
            AddLine(Loc.GetString("cf-access-warning-incapacitated"));

        if ((blockers & CFRecipeAccessBlockers.MissingMind) != 0)
            AddLine(Loc.GetString("cf-access-warning-missing-mind"));

        if ((blockers & CFRecipeAccessBlockers.Department) != 0 && recipe.AvailableFaction.Count > 0)
        {
            var names = new List<string>(recipe.AvailableFaction.Count);
            foreach (var deptId in recipe.AvailableFaction)
            {
                names.Add(_proto.TryIndex(deptId, out var dept)
                    ? Loc.GetString(dept.Name)
                    : deptId.Id);
            }

            AddLine(Loc.GetString("cf-access-warning-departments", ("departments", string.Join(", ", names))));
        }

        if ((blockers & CFRecipeAccessBlockers.Job) != 0 && recipe.AvailableJobs.Count > 0)
        {
            var names = new List<string>(recipe.AvailableJobs.Count);
            foreach (var jobId in recipe.AvailableJobs)
            {
                names.Add(_proto.TryIndex(jobId, out var job)
                    ? job.LocalizedName
                    : jobId.Id);
            }

            AddLine(Loc.GetString("cf-access-warning-jobs", ("jobs", string.Join(", ", names))));
        }

        if (!hasLine)
            return;

        _accessWarning.Visible = true;
        _accessWarning.SetMessage(msg);
    }

    private void ShowDisassembleDetails(CFWorkbenchDisassembleEntry entry)
    {
        _accessWarning.SetMessage(string.Empty);
        _accessWarning.Visible = false;
        _blueprintUses.SetMessage(string.Empty);
        _blueprintUses.Visible = false;

        if (!_proto.TryIndex(entry.Recipe, out var recipe) ||
            !_proto.TryIndex(recipe.Result, out var resultProto))
        {
            ClearDetails();
            return;
        }

        _itemView.Texture = _spriteSystem.GetPrototypeIcon(resultProto).Default;
        _itemName.Text = entry.Name;

        var chanceMessage = new FormattedMessage();
        chanceMessage.AddMarkupOrThrow(Loc.GetString("cf-disassemble-chance", ("chance", (int)(recipe.DisassembleChance * 100))));
        _itemDescription.SetMessage(chanceMessage);

        var returnsLabel = new Label
        {
            Text = Loc.GetString("cf-disassemble-returns"),
            StyleClasses = { "LabelSubText" }
        };
        _requirementsList.AddChild(returnsLabel);

        foreach (var req in recipe.Requirements)
        {
            if (req is not (CFProtoIdResource or CFStackResource))
                continue;

            var title = req.GetRequirementTitle(_proto);
            var chance = (int)(recipe.DisassembleChance * 100);
            var label = new Label { Text = $"  - {title} ({chance}%)" };
            _requirementsList.AddChild(label);
        }

        _craftButton.Disabled = _isOperationInProgress;
    }

    private void ClearDetails()
    {
        _itemView.Texture = null;
        _itemName.Text = string.Empty;
        _itemDescription.SetMessage(string.Empty);
        _accessWarning.SetMessage(string.Empty);
        _accessWarning.Visible = false;
        _blueprintUses.SetMessage(string.Empty);
        _blueprintUses.Visible = false;
        _craftButton.Disabled = true;
    }

    private void SyncContainers()
    {
        SyncContainerList(_storageItems, _storageList, _storageRowCache, isRecipe: false);
        SyncContainerList(_recipeItems, _recipeBookList, _recipeRowCache, isRecipe: true);
    }

    private void SyncContainerList(
        List<CFWorkbenchStoredEntry> items,
        BoxContainer container,
        Dictionary<NetEntity, CFStoredItemRow> cache,
        bool isRecipe)
    {
        var currentEntities = new HashSet<NetEntity>();

        foreach (var entry in items)
        {
            currentEntities.Add(entry.Entity);

            if (cache.TryGetValue(entry.Entity, out var existingRow))
            {
                existingRow.UpdateEntry(entry);
            }
            else
            {
                var row = new CFStoredItemRow(entry, isRecipe);
                row.OnRemoveRequest += (entity, fromRecipes) => OnRemoveRequest?.Invoke(entity, fromRecipes);
                cache[entry.Entity] = row;
                container.AddChild(row);
            }
        }

        foreach (var entity in cache.Keys.ToArray())
        {
            if (!currentEntities.Contains(entity))
            {
                cache[entity].Orphan();
                cache.Remove(entity);
            }
        }
    }

}
