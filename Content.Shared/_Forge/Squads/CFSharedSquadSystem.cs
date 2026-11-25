using Content.Shared._Forge.Factions;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Squads;

/// <summary>
///     Shared base system for the Forge dynamic squad system.
///     Provides read-only API for squad queries.
/// </summary>
/// <remarks>
///     All mutations are handled by the Server system.
///     Validation methods are virtual and implemented on server.
/// </remarks>
public abstract class CFSharedSquadSystem : EntitySystem
{

    /// <summary>
    ///     Maximum characters for squad name.
    /// </summary>
    public const int MaxSquadNameLength = 24;

    /// <summary>
    ///     Maximum characters for callsign.
    /// </summary>
    public const int MaxCallsignLength = 16;

    /// <summary>
    ///     Invite timeout in seconds.
    /// </summary>
    public const float InviteTimeoutSeconds = 30f;

    #region Public Read API

    /// <summary>
    ///     Checks if an entity is in a squad.
    /// </summary>
    public bool IsInSquad(EntityUid entity)
    {
        return HasComp<CFSquadMemberComponent>(entity);
    }

    /// <summary>
    ///     Gets the squad entity for a member.
    /// </summary>
    /// <returns>Squad EntityUid or null if not in squad.</returns>
    public EntityUid? GetSquad(EntityUid member)
    {
        if (!TryComp<CFSquadMemberComponent>(member, out var comp))
            return null;

        return comp.Squad;
    }

    /// <summary>
    ///     Checks if an entity is a squad leader.
    /// </summary>
    public bool IsSquadLeader(EntityUid entity)
    {
        return HasComp<CFSquadLeaderComponent>(entity);
    }

    /// <summary>
    ///     Gets all members of a squad (including leader).
    /// </summary>
    /// <returns>Set of member EntityUids, or empty set if squad invalid.</returns>
    public IReadOnlySet<EntityUid> GetSquadMembers(EntityUid squad)
    {
        if (!TryComp<CFSquadTeamComponent>(squad, out var comp))
            return new HashSet<EntityUid>();

        return comp.Members;
    }

    /// <summary>
    ///     Gets the leader of a squad.
    /// </summary>
    /// <returns>Leader EntityUid or null if squad invalid.</returns>
    public EntityUid? GetSquadLeader(EntityUid squad)
    {
        if (!TryComp<CFSquadTeamComponent>(squad, out var comp))
            return null;

        return comp.Leader;
    }

    /// <summary>
    ///     Gets squad name.
    /// </summary>
    /// <returns>Squad name or null if squad invalid.</returns>
    public string? GetSquadName(EntityUid squad)
    {
        if (!TryComp<CFSquadTeamComponent>(squad, out var comp))
            return null;

        return comp.Name;
    }

    /// <summary>
    ///     Gets a member's callsign.
    /// </summary>
    /// <returns>Callsign or null if not set or invalid.</returns>
    public string? GetMemberCallsign(EntityUid squad, EntityUid member)
    {
        if (!TryComp<CFSquadTeamComponent>(squad, out var comp))
            return null;

        return comp.Callsigns.GetValueOrDefault(member);
    }

    /// <summary>
    ///     Gets the squad's faction.
    /// </summary>
    public ProtoId<CFPrimaryFactionPrototype>? GetSquadFaction(EntityUid squad)
    {
        if (!TryComp<CFSquadTeamComponent>(squad, out var comp))
            return null;

        return comp.Faction;
    }

    /// <summary>
    ///     Gets current member count.
    /// </summary>
    public int GetSquadMemberCount(EntityUid squad)
    {
        if (!TryComp<CFSquadTeamComponent>(squad, out var comp))
            return 0;

        return comp.Members.Count;
    }

    /// <summary>
    ///     Gets max member count for a squad.
    /// </summary>
    public int GetSquadMaxMembers(EntityUid squad)
    {
        if (!TryComp<CFSquadTeamComponent>(squad, out var comp))
            return 0;

        return comp.MaxMembers;
    }

    /// <summary>
    ///     Checks if a squad is full (deprecated - use GetRemainingSquadPoints instead).
    /// </summary>
    public bool IsSquadFull(EntityUid squad)
    {
        if (!TryComp<CFSquadTeamComponent>(squad, out var comp))
            return true;

        return comp.Members.Count >= comp.MaxMembers;
    }

    /// <summary>
    ///     Gets remaining squad points (MaxSquadPoints - UsedSquadPoints).
    /// </summary>
    public int GetRemainingSquadPoints(EntityUid squad)
    {
        if (!TryComp<CFSquadTeamComponent>(squad, out var comp))
            return 0;

        return comp.MaxSquadPoints - comp.UsedSquadPoints;
    }

    /// <summary>
    ///     Checks if a member with given cohesion cost can fit in the squad.
    /// </summary>
    public bool CanFitMember(EntityUid squad, int cohesionCost)
    {
        return GetRemainingSquadPoints(squad) >= cohesionCost;
    }

    /// <summary>
    ///     Checks if two entities are in the same squad.
    /// </summary>
    public bool AreInSameSquad(EntityUid entity1, EntityUid entity2)
    {
        var squad1 = GetSquad(entity1);
        var squad2 = GetSquad(entity2);

        if (squad1 == null || squad2 == null)
            return false;

        return squad1 == squad2;
    }

    #endregion

    #region Validation

    /// <summary>
    ///     Validates if two entities can be in the same squad (faction check).
    ///     Override in server system with actual faction logic.
    /// </summary>
    public virtual bool CanBeInSameSquad(EntityUid entity1, EntityUid entity2)
    {
        // Default: allow (server will do real validation)
        return true;
    }

    /// <summary>
    ///     Validates if an inviter can invite a target to their squad.
    ///     Override in server system with actual validation logic.
    /// </summary>
    /// <param name="inviter">Entity sending the invite.</param>
    /// <param name="target">Entity being invited.</param>
    /// <param name="reason">Localization key for failure reason.</param>
    /// <returns>True if invite is valid.</returns>
    public virtual bool CanInvite(EntityUid inviter, EntityUid target, out string? reason)
    {
        reason = null;
        // Default: allow (server will do real validation)
        return true;
    }

    /// <summary>
    ///     Validates a squad name.
    /// </summary>
    public bool IsValidSquadName(string name, out string? reason)
    {
        reason = null;

        if (string.IsNullOrWhiteSpace(name))
        {
            reason = "cf-squad-error-name-empty";
            return false;
        }

        if (name.Length > MaxSquadNameLength)
        {
            reason = "cf-squad-error-name-too-long";
            return false;
        }

        return true;
    }

    /// <summary>
    ///     Validates a callsign.
    /// </summary>
    public bool IsValidCallsign(string callsign, out string? reason)
    {
        reason = null;

        // Empty callsign is allowed (clears it)
        if (string.IsNullOrEmpty(callsign))
            return true;

        if (callsign.Length > MaxCallsignLength)
        {
            reason = "cf-squad-error-callsign-too-long";
            return false;
        }

        return true;
    }

    #endregion

    #region Helpers

    /// <summary>
    ///     Gets the display name for an entity.
    /// </summary>
    protected string GetEntityName(EntityUid entity)
    {
        return Name(entity);
    }

    /// <summary>
    ///     Generates default squad name from leader name.
    /// </summary>
    protected string GenerateDefaultSquadName(EntityUid leader)
    {
        var leaderName = GetEntityName(leader);
        var defaultName = $"{leaderName}'s Squad";

        // Truncate if too long
        if (defaultName.Length > MaxSquadNameLength)
            defaultName = defaultName[..MaxSquadNameLength];

        return defaultName;
    }

    #endregion
}
