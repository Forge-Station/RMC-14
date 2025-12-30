using Content.Server.Radio;
using Content.Server.Radio.Components;
using Content.Server.Radio.EntitySystems;
using Content.Shared._Forge.Radio;
using Content.Shared.Examine;
using Content.Shared.Radio;
using Content.Shared.UserInterface;
using Robust.Server.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Radio;

/// <summary>
///     Server logic for the Forge handheld radio UI: keeps mic/speaker toggles
///     and frequency in sync with the entity and filters traffic by frequency.
/// </summary>
public sealed class ForgeHandheldRadioSystem : EntitySystem
{
    private const int MaxRecentFrequencies = 3;
    private const string ForgeChannelId = "ForgeHandheld";

    [Dependency] private readonly RadioDeviceSystem _radioDevice = null!;
    [Dependency] private readonly UserInterfaceSystem _ui = null!;
    [Dependency] private readonly IPrototypeManager _prototype = null!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ForgeHandheldRadioComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<ForgeHandheldRadioComponent, BeforeActivatableUIOpenEvent>(OnBeforeUiOpened);
        SubscribeLocalEvent<ForgeHandheldRadioComponent, ToggleHandheldRadioMicMessage>(OnToggleMic);
        SubscribeLocalEvent<ForgeHandheldRadioComponent, ToggleHandheldRadioSpeakerMessage>(OnToggleSpeaker);
        SubscribeLocalEvent<ForgeHandheldRadioComponent, SelectHandheldRadioFrequencyMessage>(OnSelectFrequency);
        SubscribeLocalEvent<ForgeHandheldRadioComponent, ExaminedEvent>(OnExamined);

        SubscribeLocalEvent<RadioReceiveAttemptEvent>(OnRadioReceiveAttempt);
        SubscribeLocalEvent<RadioSendAttemptEvent>(OnRadioSendAttempt);
    }

    private void OnStartup(EntityUid uid, ForgeHandheldRadioComponent component, ComponentStartup args)
    {
        component.Frequency = ClampFrequency(component, component.Frequency);
        NormalizeRecent(component);
        UpdateUi(uid, component);
    }

    private void OnBeforeUiOpened(EntityUid uid, ForgeHandheldRadioComponent component, ref BeforeActivatableUIOpenEvent args)
    {
        UpdateUi(uid, component);
    }

    private void OnToggleMic(EntityUid uid, ForgeHandheldRadioComponent component, ref ToggleHandheldRadioMicMessage args)
    {
        _radioDevice.SetMicrophoneEnabled(uid, args.Actor, args.Enabled, quiet: true);
        UpdateUi(uid, component);
    }

    private void OnToggleSpeaker(EntityUid uid, ForgeHandheldRadioComponent component, ref ToggleHandheldRadioSpeakerMessage args)
    {
        _radioDevice.SetSpeakerEnabled(uid, args.Actor, args.Enabled, quiet: true);
        UpdateUi(uid, component);
    }

    private void OnSelectFrequency(EntityUid uid, ForgeHandheldRadioComponent component, ref SelectHandheldRadioFrequencyMessage args)
    {
        // Null or invalid input acts as a refresh request.
        if (args.Frequency is null)
        {
            UpdateUi(uid, component);
            return;
        }

        var newFrequency = ClampFrequency(component, args.Frequency.Value);
        component.Frequency = newFrequency;

        UpdateUi(uid, component);
    }

    private void OnExamined(EntityUid uid, ForgeHandheldRadioComponent component, ExaminedEvent args)
    {
        var channel = _prototype.Index<RadioChannelPrototype>(ForgeChannelId);

        args.PushMarkup(Loc.GetString("handheld-radio-forge-frequency-examine",
            ("frequency", component.Frequency),
            ("color", channel.Color)));
    }

    private void OnRadioReceiveAttempt(ref RadioReceiveAttemptEvent args)
    {
        if (args.Channel.ID != ForgeChannelId)
            return;

        // Require ForgeHandheldRadioComponent for both source and receiver
        if (!TryComp<ForgeHandheldRadioComponent>(args.RadioSource, out var sourceForge) ||
            !TryComp<ForgeHandheldRadioComponent>(args.RadioReceiver, out var receiverForge))
        {
            args.Cancelled = true;
            return;
        }

        // Only allow communication if frequencies match
        if (sourceForge.Frequency != receiverForge.Frequency)
            args.Cancelled = true;
    }

    private void OnRadioSendAttempt(ref RadioSendAttemptEvent args)
    {
        if (args.Channel.ID != ForgeChannelId)
            return;

        if (args.Cancelled)
            return;

        if (!TryComp<ForgeHandheldRadioComponent>(args.RadioSource, out var forge))
            return;

        var freq = ClampFrequency(forge, forge.Frequency);
        forge.Frequency = freq;
        AddRecentFrequency(forge, freq);
        UpdateUi(args.RadioSource, forge);
    }

    private static int ClampFrequency(ForgeHandheldRadioComponent component, int requested)
    {
        return Math.Clamp(requested, component.MinFrequency, component.MaxFrequency);
    }

    private static void AddRecentFrequency(ForgeHandheldRadioComponent component, int frequency)
    {
        // Avoid duplicates and keep the most recent first.
        component.RecentFrequencies.Remove(frequency);
        component.RecentFrequencies.Insert(0, frequency);

        if (component.RecentFrequencies.Count > MaxRecentFrequencies)
            component.RecentFrequencies.RemoveRange(MaxRecentFrequencies, component.RecentFrequencies.Count - MaxRecentFrequencies);
    }

    private static void NormalizeRecent(ForgeHandheldRadioComponent component)
    {
        var seen = new HashSet<int>();

        var index = 0;
        while (index < component.RecentFrequencies.Count)
        {
            var clamped = ClampFrequency(component, component.RecentFrequencies[index]);

            if (!seen.Add(clamped))
            {
                component.RecentFrequencies.RemoveAt(index);
                continue;
            }

            component.RecentFrequencies[index] = clamped;
            index++;
        }

        if (component.RecentFrequencies.Count > MaxRecentFrequencies)
            component.RecentFrequencies.RemoveRange(MaxRecentFrequencies, component.RecentFrequencies.Count - MaxRecentFrequencies);
    }

    private void UpdateUi(EntityUid uid, ForgeHandheldRadioComponent component)
    {
        var micEnabled = TryComp<RadioMicrophoneComponent>(uid, out var mic) && mic.Enabled;
        var speakerEnabled = TryComp<RadioSpeakerComponent>(uid, out var speaker) && speaker.Enabled;

        var state = new HandheldRadioBoundUIState(
            micEnabled,
            speakerEnabled,
            component.Frequency,
            component.MinFrequency,
            component.MaxFrequency,
            component.RecentFrequencies.ToArray());

        _ui.SetUiState(uid, HandheldRadioUiKey.Key, state);
    }
}
