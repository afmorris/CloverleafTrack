using CloverleafTrack.Models.Enums;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.DataAccess.Dtos;

/// <summary>A recent meet whose results are complete.</summary>
public class LatestMeetDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string SeasonName { get; set; } = string.Empty;
    /// <summary>Everyone with a mark that season, relays included.</summary>
    public int SeasonAthletes { get; set; }
    public bool HasRecord { get; set; }
    public bool HasTopTen { get; set; }
    public bool HasPersonalRecord { get; set; }
}

/// <summary>A mark that broke a school record, with the record it replaced.</summary>
public class RecordBreakDto
{
    public int MeetId { get; set; }
    public string MeetName { get; set; } = string.Empty;
    public DateTime MeetDate { get; set; }
    public int EventId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public EventType EventType { get; set; }
    public EventCategory? EventCategory { get; set; }
    public Environment Environment { get; set; }
    public Gender Gender { get; set; }
    public double? TimeSeconds { get; set; }
    public double? DistanceInches { get; set; }
    /// <summary>Null for a relay.</summary>
    public string? AthleteName { get; set; }
    public string? RelayNames { get; set; }
    /// <summary>The place in the whole meet. Null when there is none, or when it is a place against one school.</summary>
    public int? Place { get; set; }
    public double? OldTimeSeconds { get; set; }
    public double? OldDistanceInches { get; set; }
    public DateTime? OldDate { get; set; }
}

/// <summary>An all-time top 10 mark by someone who is still on the team, or a relay record whose whole lineup is.</summary>
public class ReturningMarkDto
{
    public string EventName { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public EventType EventType { get; set; }
    public Environment Environment { get; set; }
    public Gender Gender { get; set; }
    public double? TimeSeconds { get; set; }
    public double? DistanceInches { get; set; }
    public int Rank { get; set; }
    /// <summary>How many marks the event has on file.</summary>
    public int EventMarks { get; set; }
    /// <summary>How many people have a mark in the event. Zero for a relay.</summary>
    public int EventAthletes { get; set; }
    public string? AthleteName { get; set; }
    public int? GraduationYear { get; set; }
    public string? RelayNames { get; set; }
}
