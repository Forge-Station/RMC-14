using System.Linq;
using Content.Shared._Forge.Factions;
using Content.Shared._Forge.Squads;
using Content.Shared.IdentityManagement;
using Robust.Server.GameObjects;

namespace Content.Server._Forge.Factions;

/// <summary>
///     Server-side system for faction terminal UI.
///     Handles opening the terminal and sending faction data to clients.
/// </summary>
public sealed class CFFactionTerminalSystem : EntitySystem
{
    [Dependency] private readonly UserInterfaceSystem _ui = default!;
    [Dependency] private readonly CFSharedPrimaryFactionSystem _faction = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CFFactionTerminalComponent, BoundUIOpenedEvent>(OnUIOpened);
    }

    private void OnUIOpened(EntityUid uid, CFFactionTerminalComponent comp, BoundUIOpenedEvent args)
    {
        var state = BuildState(args.Actor);
        var message = new CFFactionTerminalStateMessage(state);

        // Send ONLY to this player (EntityUid overload), not broadcast to all viewers
        _ui.ServerSendUiMessage(uid, CFFactionTerminalUiKey.Key, message, args.Actor);
    }

    private CFFactionTerminalState BuildState(EntityUid player)
    {
        // Get player's faction
        var playerFaction = _faction.GetPrimaryFaction(player);
        if (playerFaction == null)
        {
            return new CFFactionTerminalState
            {
                HasFaction = false,
                Members = new List<CFFactionMemberData>(),
                Relations = new List<CFFactionRelationData>(),
                Squads = new List<CFFactionSquadData>()
            };
        }

        var factionProto = _faction.GetFactionPrototype(playerFaction.Value);
        var factionName = factionProto != null
            ? Loc.GetString(factionProto.Name)
            : playerFaction.Value.Id;

        // Collect faction members
        var members = new List<CFFactionMemberData>();
        var query = EntityQueryEnumerator<CFPrimaryFactionMemberComponent>();

        while (query.MoveNext(out var entity, out var memberComp))
        {
            // Only include members of the same faction
            if (memberComp.PrimaryFaction != playerFaction.Value)
                continue;

            var name = MetaData(entity).EntityName;

            // Get personal reputation within own faction
            var rep = memberComp.Reputation.GetValueOrDefault(playerFaction.Value, 0);

            members.Add(new CFFactionMemberData
            {
                Name = name,
                JobTitle = memberComp.JobTitle,
                JobIcon = memberComp.JobIcon,
                Reputation = rep,
                Level = CFReputationLevelExtensions.GetLevelFromValue(rep)
            });
        }

        // Sort by reputation descending (most respected first)
        members = members.OrderByDescending(m => m.Reputation).ToList();

        // Collect global relations with other factions
        var relations = new List<CFFactionRelationData>();

        foreach (var otherFaction in _faction.GetAllFactions())
        {
            // Skip own faction
            if (otherFaction.ID == playerFaction.Value)
                continue;

            var globalRep = _faction.GetGlobalReputation(playerFaction.Value, otherFaction.ID);

            relations.Add(new CFFactionRelationData
            {
                FactionId = otherFaction.ID,
                FactionName = Loc.GetString(otherFaction.Name),
                Reputation = globalRep
            });
        }

        // Sort relations alphabetically by faction name
        relations = relations.OrderBy(r => r.FactionName).ToList();

        // Collect active squads for this faction
        var squads = new List<CFFactionSquadData>();
        var squadQuery = EntityQueryEnumerator<CFSquadTeamComponent>();

        while (squadQuery.MoveNext(out _, out var teamComp))
        {
            // Only include squads belonging to player's faction
            if (teamComp.Faction != playerFaction.Value)
                continue;

            var squadData = new CFFactionSquadData
            {
                Name = teamComp.Name,
                MemberCount = teamComp.Members.Count
            };

            // Build member icons list (leader first)
            if (teamComp.Leader.Valid)
            {
                squadData.Members.Add(CreateSquadMemberIconData(teamComp.Leader, true));
            }

            // Add other members (sorted alphabetically by name)
            var otherMembers = teamComp.Members
                .Where(m => m != teamComp.Leader)
                .Select(m => CreateSquadMemberIconData(m, false))
                .OrderBy(m => m.Name)
                .ToList();

            squadData.Members.AddRange(otherMembers);
            squads.Add(squadData);
        }

        // Sort squads alphabetically by name
        squads = squads.OrderBy(s => s.Name).ToList();

        return new CFFactionTerminalState
        {
            HasFaction = true,
            PlayerFactionName = factionName,
            Members = members,
            Relations = relations,
            Squads = squads
        };
    }

    private CFFactionSquadMemberIconData CreateSquadMemberIconData(EntityUid uid, bool isLeader)
    {
        var name = Identity.Name(uid, EntityManager);

        // Get job info from faction member component
        TryComp<CFPrimaryFactionMemberComponent>(uid, out var factionMember);

        return new CFFactionSquadMemberIconData
        {
            Name = name,
            JobTitle = factionMember?.JobTitle,
            JobIcon = factionMember?.JobIcon,
            IsLeader = isLeader
        };
    }
}
