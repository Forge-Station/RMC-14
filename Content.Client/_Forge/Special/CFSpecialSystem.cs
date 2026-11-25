using Content.Shared._Forge.Special;
using Robust.Client.Player;

namespace Content.Client._Forge.Special;

/// <summary>
///     Client-side system for S.P.E.C.I.A.L. character stats.
///     Handles UI refresh when networked state changes.
/// </summary>
public sealed class CFSpecialSystem : CFSharedSpecialSystem
{
    [Dependency] private readonly IPlayerManager _player = null!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CFSpecialComponent, AfterAutoHandleStateEvent>(OnSpecialState);
    }

    private void OnSpecialState(Entity<CFSpecialComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        // Only refresh if this is the local player's entity
        if (_player.LocalEntity != ent.Owner)
            return;

        RefreshUI(ent);
    }

    private void RefreshUI(EntityUid ent)
    {
        try
        {
            if (!TryComp(ent, out UserInterfaceComponent? ui))
                return;

            foreach (var bui in ui.ClientOpenInterfaces.Values)
            {
                if (bui is CFSpecialBui specialBui)
                    specialBui.Refresh();
            }
        }
        catch (Exception e)
        {
            Log.Error($"Error refreshing {nameof(CFSpecialBui)}\n{e}");
        }
    }
}
