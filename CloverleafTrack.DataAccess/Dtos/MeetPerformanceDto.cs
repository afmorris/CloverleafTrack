using CloverleafTrack.Models.Enums;

namespace CloverleafTrack.DataAccess.Dtos;

public class MeetPerformanceDto
{
    public int PerformanceId { get; set; }
    public int EventId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public int EventSortOrder { get; set; }
    public EventCategory EventCategory { get; set; }
    public Gender EventGender { get; set; }
    public EventType EventType { get; set; }
    public int? AthleteId { get; set; }
    public string AthleteName { get; set; } = string.Empty;
    public double? TimeSeconds { get; set; }
    public double? DistanceInches { get; set; }
    public bool PersonalBest { get; set; }
    public bool PRAtTime { get; set; }
    public double? PreviousBest { get; set; }
    public bool SRAtTime { get; set; }
    /// <summary>Beat an earlier mark for the school record. <see cref="SRAtTime"/> is also true on the first mark on file, which beat nothing.</summary>
    public bool BrokeRecord { get; set; }
    public bool SchoolRecord { get; set; }
    public bool SeasonBest { get; set; }
    public ResultStatus ResultStatus { get; set; }
    public int? AllTimeRank { get; set; }
    public int EventCategorySortOrder { get; set; }
}