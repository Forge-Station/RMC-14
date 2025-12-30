using Content.Shared._Forge.Radio;
using JetBrains.Annotations;

namespace Content.Client._Forge.Radio.UI;

[UsedImplicitly]
public sealed class HandheldRadioBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [ViewVariables]
    private HandheldRadioMenu? _menu;

    protected override void Open()
    {
        base.Open();

        _menu = new();

        _menu.OnMicPressed += enabled => SendMessage(new ToggleHandheldRadioMicMessage(enabled));
        _menu.OnSpeakerPressed += enabled => SendMessage(new ToggleHandheldRadioSpeakerMessage(enabled));
        _menu.OnFrequencyChanged += SendFrequencyIfValid;

        _menu.OnClose += OnMenuClose;
        _menu.OpenCentered();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
            return;
        _menu?.Close();
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is not HandheldRadioBoundUIState msg)
            return;

        _menu?.Update(msg);
    }

    private void OnMenuClose()
    {
        if (_menu != null)
            SendFrequencyIfValid(_menu.LastFrequency);

        Close();
    }

    private void SendFrequencyIfValid(string frequency)
    {
        if (int.TryParse(frequency.Trim(), out var intFreq) && intFreq > 0)
            SendMessage(new SelectHandheldRadioFrequencyMessage(intFreq));
    }
}
