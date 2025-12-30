using System.Linq;
using Content.Server.GameTicking;
using Content.Server.GameTicking.Events;
using Content.Server.Station.Components;
using Content.Server.Station.Systems;
using Content.Shared._Forge.Station.Components;
using Content.Shared.GameTicking;
using Robust.Shared.EntitySerialization;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map;
using Robust.Shared.Utility;

namespace Content.Server._Forge.Station.Systems;

/// <summary>
/// Loads additional station maps during lobby and initializes them before the round starts.
/// </summary>
public sealed class CFStationAdditionalMapSystem : EntitySystem
{
    [Dependency] private readonly SharedMapSystem _mapSystem = null!;
    [Dependency] private readonly MapLoaderSystem _mapLoader = null!;

    private readonly Dictionary<EntityUid, List<MapId>> _stationAdditionalMaps = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PostGameMapLoad>(OnPostGameMapLoad, after: [typeof(StationSystem)]);

        SubscribeLocalEvent<RoundStartingEvent>(OnRoundStarting);

        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    private void OnPostGameMapLoad(PostGameMapLoad ev)
    {
        var query = EntityQueryEnumerator<CFStationAdditionalMapComponent, StationDataComponent>();
        while (query.MoveNext(out var stationUid, out var additionalMapComp, out var stationData))
        {
            if (_stationAdditionalMaps.ContainsKey(stationUid))
            {
                Log.Debug($"[CFStationAdditionalMap] Station {ToPrettyString(stationUid)} already processed, skipping");
                continue;
            }

            var gridsSnapshot = stationData.Grids.ToList();
            var isStationOnThisMap = false;
            foreach (var grid in gridsSnapshot)
            {
                if (Transform(grid).MapID == ev.Map)
                {
                    isStationOnThisMap = true;
                    break;
                }
            }

            if (!isStationOnThisMap)
                continue;

            if (additionalMapComp.MapPaths.Count == 0)
            {
                Log.Warning($"[CFStationAdditionalMap] Station {ToPrettyString(stationUid)} has CFStationAdditionalMapComponent but MapPaths list is empty!");
                continue;
            }

            Log.Info($"[CFStationAdditionalMap] Loading {additionalMapComp.MapPaths.Count} additional maps for station {ToPrettyString(stationUid)}");

            var loadedMaps = new List<MapId>();
            var failedPaths = new List<ResPath>();

            foreach (var mapPath in additionalMapComp.MapPaths)
            {
                var mapId = LoadAdditionalMap(stationUid, mapPath);
                if (mapId != null)
                {
                    loadedMaps.Add(mapId.Value);
                }
                else
                {
                    failedPaths.Add(mapPath);
                }
            }

            if (loadedMaps.Count > 0)
            {
                _stationAdditionalMaps[stationUid] = loadedMaps;
                Log.Info($"[CFStationAdditionalMap] Successfully loaded {loadedMaps.Count}/{additionalMapComp.MapPaths.Count} additional maps for station {ToPrettyString(stationUid)}");
            }

            if (failedPaths.Count > 0)
            {
                var failedPathsStr = string.Join(", ", failedPaths);
                Log.Error($"[CFStationAdditionalMap] Failed to load {failedPaths.Count} map(s) for station {ToPrettyString(stationUid)}: {failedPathsStr}");
            }

            if (loadedMaps.Count == 0 && additionalMapComp.MapPaths.Count > 0)
            {
                Log.Error($"[CFStationAdditionalMap] CRITICAL: All {additionalMapComp.MapPaths.Count} additional maps failed to load for station {ToPrettyString(stationUid)}!");
            }
        }
    }

    private void OnRoundStarting(RoundStartingEvent ev)
    {
        var stationsToCleanup = new List<EntityUid>();

        foreach (var (stationUid, mapIds) in _stationAdditionalMaps)
        {
            if (!TryComp<CFStationAdditionalMapComponent>(stationUid, out var comp))
            {
                Log.Warning($"[CFStationAdditionalMap] Station {stationUid} was deleted but has {mapIds.Count} orphaned additional maps - cleaning up");

                foreach (var mapId in mapIds)
                {
                    if (_mapSystem.MapExists(mapId))
                    {
                        var mapUid = _mapSystem.GetMap(mapId);
                        QueueDel(mapUid);
                        Log.Debug($"[CFStationAdditionalMap] Deleted orphaned map {mapId}");
                    }
                }

                stationsToCleanup.Add(stationUid);
                continue;
            }

            if (!comp.DoMapInit)
                continue;

            Log.Info($"[CFStationAdditionalMap] Initializing {mapIds.Count} additional maps for station {ToPrettyString(stationUid)}");

            var mapsToRemove = new List<MapId>();

            foreach (var mapId in mapIds)
            {
                try
                {
                    _mapSystem.InitializeMap(mapId, unpause: true);
                    Log.Debug($"[CFStationAdditionalMap] Initialized map {mapId}");
                }
                catch (ArgumentException e) when (e.Message.Contains("does not exist"))
                {
                    Log.Error($"[CFStationAdditionalMap] Map {mapId} was deleted before initialization for station {ToPrettyString(stationUid)}: {e.Message}");
                    mapsToRemove.Add(mapId);
                }
                catch (ArgumentException e) when (e.Message.Contains("already initialized"))
                {
                    Log.Warning($"[CFStationAdditionalMap] Map {mapId} already initialized (possible duplicate call) for station {ToPrettyString(stationUid)}: {e.Message}");
                }
                catch (Exception e)
                {
                    Log.Error($"[CFStationAdditionalMap] Unexpected error initializing map {mapId} for station {ToPrettyString(stationUid)}");
                    Log.Error($"Exception: {e}");
                    mapsToRemove.Add(mapId);
                }
            }

            if (mapsToRemove.Count > 0)
            {
                foreach (var mapId in mapsToRemove)
                {
                    mapIds.Remove(mapId);
                }
                Log.Debug($"[CFStationAdditionalMap] Removed {mapsToRemove.Count} failed maps from tracking for station {ToPrettyString(stationUid)}");
            }
        }

        foreach (var stationUid in stationsToCleanup)
        {
            _stationAdditionalMaps.Remove(stationUid);
        }
    }

    private void OnRoundRestart(RoundRestartCleanupEvent ev)
    {
        _stationAdditionalMaps.Clear();
    }

    /// <summary>
    /// Loads a single additional map without initializing it. Returns MapId on success.
    /// </summary>
    private MapId? LoadAdditionalMap(EntityUid stationUid, ResPath mapPath)
    {
        Log.Info($"[CFStationAdditionalMap] Loading additional map {mapPath} for station {ToPrettyString(stationUid)}");

        // Configure map loading options
        var options = DeserializationOptions.Default with
        {
            InitializeMaps = false,
            PauseMaps = true,
        };

        if (!_mapLoader.TryLoadMap(mapPath, out var loadedMap, out var loadedGrids, options))
        {
            Log.Error($"[CFStationAdditionalMap] Failed to load map from {mapPath} for station {ToPrettyString(stationUid)}!");
            return null;
        }

        var mapId = loadedMap.Value.Comp.MapId;
        Log.Info($"[CFStationAdditionalMap] Successfully loaded {loadedGrids.Count} grids from {mapPath} (MapId: {mapId}) for station {ToPrettyString(stationUid)}");

        return mapId;
    }
}
