using CloverleafTrack.Models.Enums;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.DataAccess.Dtos;

public class AthletePerformanceDto
{
    public int PerformanceId { get; set; }
    public Environment Environment { get; set; }
    public int EventId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public int EventCategorySortOrder { get; set; }
    public int EventSortOrder { get; set; }
    public EventType EventType { get; set; }
    public double? TimeSeconds { get; set; }
    public double? DistanceInches { get; set; }
    public bool PersonalBest { get; set; }
    public bool PRAtTime { get; set; }
    public double? PreviousBest { get; set; }
    public bool SRAtTime { get; set; }
    /// <summary>A school record that beat an earlier one. False for an event's first mark on file, which SRAtTime flags too.</summary>
    public bool BrokeRecord { get; set; }
    public bool SchoolRecord { get; set; }
    public bool SeasonBest { get; set; }
    /// <summary>Only non-Mark values come from <c>GetNoMarkResultsForAthleteAsync</c>; the main performance query returns marks only.</summary>
    public ResultStatus ResultStatus { get; set; }
    /// <summary>Only for a result whose mark isn't on file: the best place on file.</summary>
    public int? Place { get; set; }
    public int? AllTimeRank { get; set; }
    public byte? Percentile { get; set; }
    public int? EventMarkCount { get; set; }
    public double? MedianValue { get; set; }
    public double? Q1Value { get; set; }
    public double? Q3Value { get; set; }
    public DateTime MeetDate { get; set; }
    public string MeetName { get; set; } = string.Empty;
    public string SeasonName { get; set; } = string.Empty;
    public DateTime SeasonStartDate { get; set; }
    public string? RelayAthletes { get; set; }
}