using Content.Shared._Forge.Factions;
using Content.Shared._Forge.Squads;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Special;

/// <summary>
///     UI key for the SPECIAL character stats window.
/// </summary>
[Serializable, NetSerializable]
public enum CFSpecialUiKey : byte
{
    Key
}

#region Messages

/// <summary>
///     Message sent when player changes a stat value (+1 or -1).
/// </summary>
[Serializable, NetSerializable]
public sealed class CFSpecialStatChangeBuiMsg : BoundUserInterfaceMessage
{
    public readonly CFSpecialStatType Stat;
    public readonly int Delta;

    public CFSpecialStatChangeBuiMsg(CFSpecialStatType stat, int delta)
    {
        Stat = stat;
        Delta = delta;
    }
}

/// <summary>
///     Message sent when player confirms and finalizes their stat allocation.
///     Contains all stat values for server-side validation.
/// </summary>
[Serializable, NetSerializable]
public sealed class CFSpecialConfirmBuiMsg : BoundUserInterfaceMessage
{
    public readonly Dictionary<CFSpecialStatType, int> Stats;

    public CFSpecialConfirmBuiMsg(Dictionary<CFSpecialStatType, int> stats)
    {
        Stats = stats;
    }
}

#endregion

#region State

/// <summary>
///     State sent from server to client for the SPECIAL UI.
/// </summary>
[Serializable, NetSerializable]
public sealed class CFSpecialBuiState : BoundUserInterfaceState
{
    /// <summary>
    ///     Current stat values.
    /// </summary>
    public readonly Dictionary<CFSpecialStatType, int> Stats;

    /// <summary>
    ///     Whether stats have been finalized (locked).
    /// </summary>
    public readonly bool IsFinalized;

    /// <summary>
    ///     Total points that must be allocated.
    /// </summary>
    public readonly int TotalPoints;

    /// <summary>
    ///     Minimum value for any stat.
    /// </summary>
    public readonly int MinStatValue;

    /// <summary>
    ///     Maximum value for any stat.
    /// </summary>
    public readonly int MaxStatValue;

    /// <summary>
    ///     Character name for header display.
    /// </summary>
    public readonly string CharacterName;

    /// <summary>
    ///     Character age for header display.
    /// </summary>
    public readonly int Age;

    /// <summary>
    ///     Character gender/sex for header display.
    /// </summary>
    public readonly string Gender;

    /// <summary>
    ///     Character species/race for header display.
    /// </summary>
    public readonly string Race;

    #region Experience Fields

    /// <summary>
    ///     Current XP accumulated towards the next level.
    /// </summary>
    public readonly int CurrentXP;

    /// <summary>
    ///     XP required to reach the next level.
    /// </summary>
    public readonly int XPForNextLevel;

    /// <summary>
    ///     Current character level (starts at 0).
    /// </summary>
    public readonly int Level;

    /// <summary>
    ///     Skill points available to spend.
    /// </summary>
    public readonly int AvailableSkillPoints;

    /// <summary>
    ///     Whether the character is at maximum level.
    /// </summary>
    public readonly bool IsMaxLevel;

    /// <summary>
    ///     Total kills tracked for this character.
    /// </summary>
    public readonly int TotalKills;

    #endregion

    #region Faction Fields

    /// <summary>
    ///     All faction reputations for the Factions tab.
    /// </summary>
    public readonly List<CFReputationDisplayData> Factions;

    #endregion

    #region Squad Fields

    /// <summary>
    ///     Whether the player is currently in a squad.
    /// </summary>
    public readonly bool InSquad;

    /// <summary>
    ///     Whether the player is the squad leader.
    /// </summary>
    public readonly bool IsSquadLeader;

    /// <summary>
    ///     The squad name (if in squad).
    /// </summary>
    public readonly string SquadName;

    /// <summary>
    ///     Current member count.
    /// </summary>
    public readonly int SquadMemberCount;

    /// <summary>
    ///     Maximum members allowed.
    /// </summary>
    public readonly int SquadMaxMembers;

    /// <summary>
    ///     List of squad members for roster display.
    /// </summary>
    public readonly List<CFSquadMemberData> SquadMembers;

    /// <summary>
    ///     The faction the squad belongs to (if any).
    /// </summary>
    public readonly string? SquadFaction;

    /// <summary>
    ///     Currently used squad points (sum of member Cohesion costs).
    /// </summary>
    public readonly int SquadUsedPoints;

    /// <summary>
    ///     Maximum squad points available (from leader's Command stat).
    /// </summary>
    public readonly int SquadMaxPoints;

    #endregion

    public CFSpecialBuiState(
        Dictionary<CFSpecialStatType, int> stats,
        bool isFinalized,
        int totalPoints,
        int minStatValue,
        int maxStatValue,
        string characterName,
        int age,
        string gender,
        string race,
        int currentXP = 0,
        int xpForNextLevel = 100,
        int level = 0,
        int availableSkillPoints = 0,
        bool isMaxLevel = false,
        int totalKills = 0,
        List<CFReputationDisplayData>? factions = null,
        // Squad fields
        bool inSquad = false,
        bool isSquadLeader = false,
        string squadName = "",
        int squadMemberCount = 0,
        int squadMaxMembers = 10,
        List<CFSquadMemberData>? squadMembers = null,
        string? squadFaction = null,
        int squadUsedPoints = 0,
        int squadMaxPoints = 0)
    {
        Stats = stats;
        IsFinalized = isFinalized;
        TotalPoints = totalPoints;
        MinStatValue = minStatValue;
        MaxStatValue = maxStatValue;
        CharacterName = characterName;
        Age = age;
        Gender = gender;
        Race = race;
        CurrentXP = currentXP;
        XPForNextLevel = xpForNextLevel;
        Level = level;
        AvailableSkillPoints = availableSkillPoints;
        IsMaxLevel = isMaxLevel;
        TotalKills = totalKills;
        Factions = factions ?? new List<CFReputationDisplayData>();
        // Squad
        InSquad = inSquad;
        IsSquadLeader = isSquadLeader;
        SquadName = squadName;
        SquadMemberCount = squadMemberCount;
        SquadMaxMembers = squadMaxMembers;
        SquadMembers = squadMembers ?? new List<CFSquadMemberData>();
        SquadFaction = squadFaction;
        SquadUsedPoints = squadUsedPoints;
        SquadMaxPoints = squadMaxPoints;
    }
}

#endregion
