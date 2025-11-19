using Content.Client._Forge.Environment.Overlays;
using Robust.Client.Graphics;

namespace Content.Client._Forge.Environment.Systems;

public sealed class CFFogOverlaySystem : EntitySystem
{
    [Dependency] private readonly IOverlayManager _overlayManager = default!;

    private FogOverlay? _overlay;

    public override void Initialize()
    {
        base.Initialize();
        EnsureOverlay();
    }

    public override void Shutdown()
    {
        base.Shutdown();
        if (_overlay != null)
            _overlayManager.RemoveOverlay(_overlay);
        _overlay = null;
    }

    private void EnsureOverlay()
    {
        if (_overlay != null)
            return;

        _overlay = new FogOverlay();
        _overlayManager.AddOverlay(_overlay);
    }
}
