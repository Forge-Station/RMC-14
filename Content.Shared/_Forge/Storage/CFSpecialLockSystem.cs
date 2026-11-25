using Content.Shared._Forge.Special;
using Content.Shared._Forge.Special.Modifiers;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Prying.Components;
using Content.Shared.Storage.Components;
using Content.Shared.Storage.EntitySystems;
using Content.Shared.Tools.Systems;
using Content.Shared.Verbs;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using Robust.Shared.Random;
using Robust.Shared.Utility;

namespace Content.Shared._Forge.Storage;

/// <summary>
///     Handles SPECIAL-based lockable crates.
///     Crates can be opened via:
///     - Crowbar (prying): Requires Strength, permanently breaks the lock
///     - Lockpick (lockpicking): Requires Agility, lock stays intact and can be re-locked
/// </summary>
public abstract class CFSpecialLockSystem : EntitySystem
{
    [Dependency] private readonly CFSharedSpecialSystem _special = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedAppearanceSystem _appearance = default!;
    [Dependency] private readonly ExamineSystemShared _examine = default!;
    [Dependency] private readonly SharedToolSystem _tool = default!;
    [Dependency] private readonly SharedEntityStorageSystem _entityStorage = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly INetManager _net = default!;

    /// <summary>
    ///     Tool quality required for prying (crowbar tool).
    /// </summary>
    private const string PryingQuality = "Prying";

    /// <summary>
    ///     Tool quality required for lockpicking (lockpick tool).
    /// </summary>
    private const string LockpickingQuality = "Lockpicking";

    public override void Initialize()
    {
        base.Initialize();

        // Block crate opening when locked
        SubscribeLocalEvent<CFSpecialLockComponent, StorageOpenAttemptEvent>(OnStorageOpenAttempt);

        // Tool interaction (lockpicks and crowbars)
        // Note: PryingSystem only handles DoorComponent, so we handle prying ourselves for crates
        SubscribeLocalEvent<CFSpecialLockComponent, InteractUsingEvent>(OnInteractUsing);

        // Bare-hands prying (for entities with PryingComponent like Power Armor)
        SubscribeLocalEvent<CFSpecialLockComponent, InteractHandEvent>(OnInteractHand);

        // DoAfter completions
        SubscribeLocalEvent<CFSpecialLockComponent, CFLockpickDoAfterEvent>(OnLockpickComplete);
        SubscribeLocalEvent<CFSpecialLockComponent, CFRelockDoAfterEvent>(OnRelockComplete);
        SubscribeLocalEvent<CFSpecialLockComponent, CFPryDoAfterEvent>(OnPryComplete);

        // Randomize on spawn
        SubscribeLocalEvent<CFSpecialLockComponent, MapInitEvent>(OnMapInit);

        // Examine verb
        SubscribeLocalEvent<CFSpecialLockComponent, GetVerbsEvent<ExamineVerb>>(OnExamine);

        // Visual updates
        SubscribeLocalEvent<CFSpecialLockComponent, ComponentStartup>(OnStartup);

        // Lockpick examine (shows durability, bonuses, etc.)
        SubscribeLocalEvent<CFLockpickComponent, ExaminedEvent>(OnLockpickExamine);
    }

    #region Storage Blocking

    private void OnStorageOpenAttempt(Entity<CFSpecialLockComponent> ent, ref StorageOpenAttemptEvent args)
    {
        if (!ent.Comp.IsLocked)
            return;

        // FORGE: Vanilla bypass - no CFSpecialComponent = lock doesn't apply at all
        if (!HasComp<CFSpecialComponent>(args.User))
            return;

        if (!args.Silent)
            _popup.PopupClient(Loc.GetString("cf-special-lock-locked"), ent.Owner, args.User);

        args.Cancelled = true;
    }

    #endregion

    #region Lockpicking

    private void OnInteractUsing(Entity<CFSpecialLockComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        // Check for prying tool (crowbar) using tool quality - NOT PryingComponent!
        // PryingSystem only handles doors, we handle crates ourselves
        if (_tool.HasQuality(args.Used, PryingQuality))
        {
            args.Handled = true;
            TryStartPry(ent, args.User, args.Used);
            return;
        }

        // Check for lockpicking tool
        if (_tool.HasQuality(args.Used, LockpickingQuality))
        {
            args.Handled = true;
            TryStartLockpick(ent, args.User, args.Used);
            return;
        }
    }

    /// <summary>
    ///     Handles bare-hands prying for entities with PryingComponent (Power Armor, Xenos).
    /// </summary>
    private void OnInteractHand(Entity<CFSpecialLockComponent> ent, ref InteractHandEvent args)
    {
        if (args.Handled)
            return;

        // Only handle if user has PryingComponent (Power Armor, Xenos, etc.)
        if (!TryComp<PryingComponent>(args.User, out var prying))
            return;

        if (!prying.Enabled)
            return;

        args.Handled = true;
        TryStartBareHandPry(ent, args.User, prying);
    }

    /// <summary>
    ///     Starts bare-hand prying for entities with PryingComponent.
    ///     Similar to TryStartPry but uses DoAfter directly instead of tool system.
    /// </summary>
    private void TryStartBareHandPry(Entity<CFSpecialLockComponent> ent, EntityUid user, PryingComponent prying)
    {
        // Lock already broken - nothing to pry
        if (ent.Comp.IsBroken)
        {
            _popup.PopupClient(Loc.GetString("cf-special-lock-broken"), ent.Owner, user);
            return;
        }

        // Lock not locked - nothing to pry
        if (!ent.Comp.IsLocked)
        {
            _popup.PopupClient(Loc.GetString("cf-special-lock-already-open"), ent.Owner, user);
            return;
        }

        // Crowbar prying disabled for this crate
        if (ent.Comp.RequiredStrength == 0)
        {
            _popup.PopupClient(Loc.GetString("cf-special-lock-no-pry"), ent.Owner, user);
            return;
        }

        // FORGE: Vanilla bypass - no CFSpecialComponent = skip stat check
        if (HasComp<CFSpecialComponent>(user) && !ValidateStrength(user, ent.Comp.RequiredStrength))
        {
            _popup.PopupClient(
                Loc.GetString("cf-special-lock-strength-too-low", ("required", ent.Comp.RequiredStrength)),
                ent.Owner,
                user,
                PopupType.SmallCaution);
            return;
        }

        // Calculate pry time with Strength modifier
        var ev = new CFGetPryTimeModifierEvent(user, ent.Comp.BasePryTime);
        RaiseLocalEvent(ref ev);

        var delay = ev.BaseTime * ev.TimeModifier;

        // Apply prying speed modifier from component
        if (prying.SpeedModifier > 0)
            delay /= prying.SpeedModifier;

        // Use DoAfter directly (no tool required)
        var doAfterArgs = new DoAfterArgs(
            EntityManager,
            user,
            TimeSpan.FromSeconds(delay),
            new CFPryDoAfterEvent(),
            ent.Owner,
            ent.Owner)
        {
            BreakOnDamage = true,
            BreakOnMove = true,
            NeedHand = false, // Bare hands
        };

        if (_doAfter.TryStartDoAfter(doAfterArgs))
            _audio.PlayPredicted(ent.Comp.PrySound, ent.Owner, user);
    }

    private void TryStartPry(Entity<CFSpecialLockComponent> ent, EntityUid user, EntityUid tool)
    {
        // Lock already broken - nothing to pry
        if (ent.Comp.IsBroken)
        {
            _popup.PopupClient(Loc.GetString("cf-special-lock-broken"), ent.Owner, user);
            return;
        }

        // Lock not locked - nothing to pry
        if (!ent.Comp.IsLocked)
        {
            _popup.PopupClient(Loc.GetString("cf-special-lock-already-open"), ent.Owner, user);
            return;
        }

        // Crowbar prying disabled for this crate
        if (ent.Comp.RequiredStrength == 0)
        {
            _popup.PopupClient(Loc.GetString("cf-special-lock-no-pry"), ent.Owner, user);
            return;
        }

        // FORGE: Vanilla bypass - no CFSpecialComponent = skip stat check
        if (HasComp<CFSpecialComponent>(user) && !ValidateStrength(user, ent.Comp.RequiredStrength))
        {
            _popup.PopupClient(
                Loc.GetString("cf-special-lock-strength-too-low", ("required", ent.Comp.RequiredStrength)),
                ent.Owner,
                user,
                PopupType.SmallCaution);
            return;
        }

        // Calculate pry time with Strength modifier
        var ev = new CFGetPryTimeModifierEvent(user, ent.Comp.BasePryTime);
        RaiseLocalEvent(ref ev);

        var delay = ev.BaseTime * ev.TimeModifier;

        // Use _tool.UseTool() - handles DoAfter internally with proper client/server sync
        var toolUsed = _tool.UseTool(
            tool,
            user,
            ent.Owner,
            delay,
            PryingQuality,
            new CFPryDoAfterEvent()
        );

        if (toolUsed)
            _audio.PlayPredicted(ent.Comp.PrySound, ent.Owner, user);
    }

    private void OnPryComplete(Entity<CFSpecialLockComponent> ent, ref CFPryDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;

        // Break the lock permanently
        ent.Comp.IsBroken = true;
        ent.Comp.IsLocked = false;
        Dirty(ent);
        UpdateVisuals(ent);

        _audio.PlayPredicted(ent.Comp.PrySound, ent.Owner, args.User);
        _popup.PopupClient(Loc.GetString("cf-special-lock-pried-open"), ent.Owner, args.User);
    }

    private void TryStartLockpick(Entity<CFSpecialLockComponent> ent, EntityUid user, EntityUid tool)
    {
        // Lock is broken - can't interact with lockpick
        if (ent.Comp.IsBroken)
        {
            _popup.PopupClient(Loc.GetString("cf-special-lock-broken"), ent.Owner, user);
            return;
        }

        // If already unlocked, try to re-lock instead
        if (!ent.Comp.IsLocked)
        {
            TryStartRelock(ent, user, tool);
            return;
        }

        // Instant unlock for lock owner - no checks, no DoAfter
        // Keep LockedByUid so owner can relock instantly too
        if (ent.Comp.LockedByUid == user)
        {
            ent.Comp.IsLocked = false;
            // Don't clear LockedByUid - owner can relock instantly
            Dirty(ent);
            UpdateVisuals(ent);
            _audio.PlayPredicted(ent.Comp.LockpickSound, ent.Owner, user);
            _popup.PopupClient(Loc.GetString("cf-special-lock-owner-unlock"), ent.Owner, user);
            return;
        }

        // Lockpicking disabled for this crate
        if (ent.Comp.RequiredAgility == 0)
        {
            _popup.PopupClient(Loc.GetString("cf-special-lock-no-pick"), ent.Owner, user);
            return;
        }

        // Get optional lockpick component for enhanced features
        TryComp<CFLockpickComponent>(tool, out var lockpick);

        // Calculate effective agility (base + lockpick bonus)
        var agilityBonus = lockpick?.AgilityBonus ?? 0;

        // Check Agility requirement with bonus
        if (!ValidateAgility(user, ent.Comp.RequiredAgility, agilityBonus))
        {
            _popup.PopupClient(
                Loc.GetString("cf-special-lock-agility-too-low", ("required", ent.Comp.RequiredAgility)),
                ent.Owner,
                user,
                PopupType.SmallCaution);
            return;
        }

        // Calculate lockpicking time with Agility modifier
        var ev = new CFGetLockpickTimeModifierEvent(user, ent.Comp.BaseLockpickTime);
        RaiseLocalEvent(ref ev);

        var delay = ev.BaseTime * ev.TimeModifier;

        // Apply lockpick speed multiplier if present
        if (lockpick != null && lockpick.SpeedMultiplier > 0)
            delay /= lockpick.SpeedMultiplier;

        // Use _tool.UseTool() - handles DoAfter internally with proper client/server sync
        _tool.UseTool(
            tool,
            user,
            ent.Owner,
            delay,
            LockpickingQuality,
            new CFLockpickDoAfterEvent()
        );
    }

    private void TryStartRelock(Entity<CFSpecialLockComponent> ent, EntityUid user, EntityUid tool)
    {
        // Check if crate is open - must close first before locking
        if (_entityStorage.IsOpen(ent.Owner))
        {
            _popup.PopupClient(Loc.GetString("cf-special-lock-close-first"), ent.Owner, user);
            return;
        }

        // Instant relock for lock owner - no DoAfter, no lockpick wear
        if (ent.Comp.LockedByUid == user)
        {
            ent.Comp.IsLocked = true;
            // LockedByUid stays the same - still the owner
            Dirty(ent);
            UpdateVisuals(ent);
            _audio.PlayPredicted(ent.Comp.LockpickSound, ent.Owner, user);
            _popup.PopupClient(Loc.GetString("cf-special-lock-relocked", ("agility", ent.Comp.RequiredAgility)), ent.Owner, user);
            return;
        }

        // Non-owner relocking: same time as unlocking (full lockpick time)
        // On completion, they become the new owner
        var ev = new CFGetLockpickTimeModifierEvent(user, ent.Comp.BaseLockpickTime);
        RaiseLocalEvent(ref ev);

        var delay = ev.BaseTime * ev.TimeModifier;

        // Use _tool.UseTool() - handles DoAfter internally with proper client/server sync
        _tool.UseTool(
            tool,
            user,
            ent.Owner,
            delay,
            LockpickingQuality,
            new CFRelockDoAfterEvent()
        );
    }

    private void OnLockpickComplete(Entity<CFSpecialLockComponent> ent, ref CFLockpickDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;

        var user = args.User;
        var tool = args.Used;

        // Get the lockpick tool (if it still exists)
        CFLockpickComponent? lockpick = null;
        if (tool != null)
            TryComp(tool.Value, out lockpick);

        // Get user's Luck stat for chance modifications
        var luck = _special.GetStat(user, CFSpecialStatType.Luck);

        // ========== ROLL 1: Base break chance (during process) ==========
        var breakChance = CFLuckModifierSystem.ApplyLuckToChance(lockpick?.BreakChance ?? 0f, luck);
        if (breakChance > 0 && _random.Prob(breakChance))
        {
            if (tool != null && lockpick != null)
                BreakLockpick(tool.Value, lockpick, user);
            _popup.PopupClient(Loc.GetString("cf-lockpick-broke-during"), ent.Owner, user);
            return; // EXIT - lock stays locked
        }

        // ========== ROLL 2: Fail chance ==========
        var failChance = CFLuckModifierSystem.ApplyLuckToChance(lockpick?.FailChance ?? 0f, luck);
        var failed = failChance > 0 && _random.Prob(failChance);

        if (failed)
        {
            // ========== ROLL 3: Break on fail ==========
            var breakOnFail = CFLuckModifierSystem.ApplyLuckToChance(lockpick?.BreakChanceOnFail ?? 0f, luck);
            if (tool != null && lockpick != null)
            {
                if (breakOnFail > 0 && _random.Prob(breakOnFail))
                {
                    BreakLockpick(tool.Value, lockpick, user);
                    _popup.PopupClient(Loc.GetString("cf-lockpick-failed-broke"), ent.Owner, user);
                }
                else
                {
                    HandleLockpickDurability(tool.Value, lockpick, user);
                    _popup.PopupClient(Loc.GetString("cf-lockpick-failed"), ent.Owner, user);
                }
            }
            else
            {
                _popup.PopupClient(Loc.GetString("cf-lockpick-failed"), ent.Owner, user);
            }
            return; // EXIT - lock stays locked
        }

        // ========== SUCCESS PATH ==========
        // ========== ROLL 4: Break on success ==========
        var breakOnSuccess = CFLuckModifierSystem.ApplyLuckToChance(lockpick?.BreakChanceOnSuccess ?? 0f, luck);
        var brokeOnSuccess = false;

        if (tool != null && lockpick != null)
        {
            if (breakOnSuccess > 0 && _random.Prob(breakOnSuccess))
            {
                BreakLockpick(tool.Value, lockpick, user);
                brokeOnSuccess = true;
            }
            else
            {
                HandleLockpickDurability(tool.Value, lockpick, user);
            }
        }

        // Unlock the lock!
        ent.Comp.IsLocked = false;
        ent.Comp.LockedByUid = null; // Clear owner on unlock
        Dirty(ent);
        UpdateVisuals(ent);

        _audio.PlayPredicted(ent.Comp.LockpickSound, ent.Owner, user);

        if (brokeOnSuccess)
            _popup.PopupClient(Loc.GetString("cf-lockpick-success-broke"), ent.Owner, user);
        else
            _popup.PopupClient(Loc.GetString("cf-special-lock-picked"), ent.Owner, user);
    }

    /// <summary>
    ///     Handles lockpick durability loss after a successful use.
    /// </summary>
    private void HandleLockpickDurability(EntityUid tool, CFLockpickComponent lockpick, EntityUid user)
    {
        // Skip if no durability system (durability = 0 means unbreakable)
        if (lockpick.MaxDurability == 0 || lockpick.DurabilityPerUse == 0)
            return;

        lockpick.Durability -= lockpick.DurabilityPerUse;
        Dirty(tool, lockpick);

        // Check if lockpick broke from use
        if (lockpick.Durability <= 0)
        {
            BreakLockpick(tool, lockpick, user);
        }
    }

    /// <summary>
    ///     Destroys a lockpick and notifies the user.
    /// </summary>
    private void BreakLockpick(EntityUid tool, CFLockpickComponent lockpick, EntityUid user)
    {
        if (lockpick.BreakSound != null)
            _audio.PlayPredicted(lockpick.BreakSound, tool, user);

        _popup.PopupClient(Loc.GetString("cf-lockpick-broken"), tool, user, PopupType.MediumCaution);

        // Only delete on server - client prediction should not delete networked entities
        if (_net.IsServer)
            QueueDel(tool);
    }

    private void OnRelockComplete(Entity<CFSpecialLockComponent> ent, ref CFRelockDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;

        // Lock the lock and update Agility requirement to locker's stat
        ent.Comp.IsLocked = true;

        // Store who locked it - they can unlock instantly later
        ent.Comp.LockedByUid = args.User;

        // Get the locker's Agility and set as new requirement
        var userAgility = _special.GetStat(args.User, CFSpecialStatType.Agility);
        ent.Comp.RequiredAgility = userAgility;

        Dirty(ent);

        UpdateVisuals(ent);

        _audio.PlayPredicted(ent.Comp.LockpickSound, ent.Owner, args.User);
        _popup.PopupClient(
            Loc.GetString("cf-special-lock-relocked", ("agility", userAgility)),
            ent.Owner,
            args.User);
    }

    #endregion

    #region Spawn Randomization

    private void OnMapInit(Entity<CFSpecialLockComponent> ent, ref MapInitEvent args)
    {
        // Randomize Strength requirement
        if (ent.Comp.MinStrength > 0 && ent.Comp.MaxStrength >= ent.Comp.MinStrength)
        {
            ent.Comp.RequiredStrength = _random.Next(ent.Comp.MinStrength, ent.Comp.MaxStrength + 1);
        }

        // Randomize Agility requirement
        if (ent.Comp.MinAgility > 0 && ent.Comp.MaxAgility >= ent.Comp.MinAgility)
        {
            ent.Comp.RequiredAgility = _random.Next(ent.Comp.MinAgility, ent.Comp.MaxAgility + 1);
        }

        Dirty(ent);
        UpdateVisuals(ent);
    }

    #endregion

    #region Examine

    private void OnExamine(Entity<CFSpecialLockComponent> ent, ref GetVerbsEvent<ExamineVerb> args)
    {
        if (!args.CanInteract || !args.CanAccess)
            return;

        var msg = new FormattedMessage();

        if (ent.Comp.IsBroken)
        {
            msg.AddMarkupOrThrow(Loc.GetString("cf-special-lock-examine-broken"));
        }
        else if (ent.Comp.IsLocked)
        {
            msg.AddMarkupOrThrow(Loc.GetString("cf-special-lock-examine-locked"));
            msg.PushNewline();

            if (ent.Comp.RequiredStrength > 0)
            {
                msg.AddMarkupOrThrow(Loc.GetString("cf-special-lock-examine-strength", ("level", ent.Comp.RequiredStrength)));
                msg.PushNewline();
            }

            if (ent.Comp.RequiredAgility > 0)
            {
                msg.AddMarkupOrThrow(Loc.GetString("cf-special-lock-examine-agility", ("level", ent.Comp.RequiredAgility)));
            }
        }
        else
        {
            msg.AddMarkupOrThrow(Loc.GetString("cf-special-lock-examine-unlocked"));
        }

        _examine.AddDetailedExamineVerb(
            args,
            ent.Comp,
            msg,
            Loc.GetString("cf-special-lock-examine-verb"),
            "/Textures/Interface/VerbIcons/lock.svg.192dpi.png",
            Loc.GetString("cf-special-lock-examine-message"));
    }

    #endregion

    #region Visuals

    private void OnStartup(Entity<CFSpecialLockComponent> ent, ref ComponentStartup args)
    {
        UpdateVisuals(ent);
    }

    private void UpdateVisuals(Entity<CFSpecialLockComponent> ent)
    {
        _appearance.SetData(ent.Owner, CFSpecialLockVisuals.IsLocked, ent.Comp.IsLocked);
        _appearance.SetData(ent.Owner, CFSpecialLockVisuals.IsBroken, ent.Comp.IsBroken);
    }

    #endregion

    #region Lockpick Examine

    private void OnLockpickExamine(EntityUid uid, CFLockpickComponent comp, ExaminedEvent args)
    {
        // Uses remaining (calculated from durability)
        if (comp.MaxDurability > 0 && comp.DurabilityPerUse > 0)
        {
            var usesRemaining = comp.Durability / comp.DurabilityPerUse;
            var maxUses = comp.MaxDurability / comp.DurabilityPerUse;
            args.PushMarkup(Loc.GetString("cf-lockpick-examine-uses",
                ("current", usesRemaining), ("max", maxUses)));
        }

        // Durability display (skip for unbreakable lockpicks with MaxDurability = 0)
        if (comp.MaxDurability > 0)
        {
            args.PushMarkup(Loc.GetString("cf-lockpick-examine-durability",
                ("current", comp.Durability), ("max", comp.MaxDurability)));
        }

        // Agility bonus
        if (comp.AgilityBonus != 0)
        {
            var sign = comp.AgilityBonus > 0 ? "+" : "";
            args.PushMarkup(Loc.GetString("cf-lockpick-examine-agility",
                ("bonus", $"{sign}{comp.AgilityBonus}")));
        }

        // Speed multiplier (only show if not 100%)
        if (Math.Abs(comp.SpeedMultiplier - 1.0f) > 0.01f)
        {
            args.PushMarkup(Loc.GetString("cf-lockpick-examine-speed",
                ("speed", $"{comp.SpeedMultiplier * 100:F0}%")));
        }

        // Break chances - show a summary if any exist
        var hasBreakChance = comp.BreakChance > 0 || comp.BreakChanceOnSuccess > 0 || comp.BreakChanceOnFail > 0;
        if (hasBreakChance)
        {
            // Calculate total "risk" for a simple display
            var maxBreak = Math.Max(comp.BreakChance, Math.Max(comp.BreakChanceOnSuccess, comp.BreakChanceOnFail));
            args.PushMarkup(Loc.GetString("cf-lockpick-examine-fragile",
                ("chance", $"{maxBreak * 100:F0}%")));
        }

        // Fail chance
        if (comp.FailChance > 0)
        {
            args.PushMarkup(Loc.GetString("cf-lockpick-examine-failchance",
                ("chance", $"{comp.FailChance * 100:F0}%")));
        }
    }

    #endregion

    #region Validation Helpers

    /// <summary>
    ///     Validates that user has sufficient Strength to pry the lock.
    ///     Players without CFSpecialComponent bypass the check.
    /// </summary>
    private bool ValidateStrength(EntityUid user, int required)
    {
        if (required == 0)
            return true;

        // Vanilla bypass - no CFSpecialComponent = always allowed
        if (!HasComp<CFSpecialComponent>(user))
            return true;

        return _special.GetStat(user, CFSpecialStatType.Strength) >= required;
    }

    /// <summary>
    ///     Validates that user has sufficient Agility to lockpick.
    ///     Players without CFSpecialComponent bypass the check.
    /// </summary>
    /// <param name="user">The user attempting to lockpick.</param>
    /// <param name="required">Required Agility level.</param>
    /// <param name="bonus">Bonus from lockpick tool (e.g., master lockpick gives +2).</param>
    private bool ValidateAgility(EntityUid user, int required, int bonus = 0)
    {
        if (required == 0)
            return true;

        // Vanilla bypass - no CFSpecialComponent = always allowed
        if (!HasComp<CFSpecialComponent>(user))
            return true;

        var effectiveAgility = _special.GetStat(user, CFSpecialStatType.Agility) + bonus;
        return effectiveAgility >= required;
    }

    #endregion
}
