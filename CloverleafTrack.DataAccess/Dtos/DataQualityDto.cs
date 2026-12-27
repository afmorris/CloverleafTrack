using CloverleafTrack.Models.Enums;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.DataAccess.Dtos;

/// <summary>Everything the data-quality report reads, in one trip.</summary>
public class DataQualityDto
{
    public List<QualityMarkDto> Marks { get; set; } = [];
    public List<QualityPersonDto> People { get; set; } = [];
    public List<QualityPlaceDto> Places { get; set; } = [];
}

/// <summary>One result, no-marks included.</summary>
public class QualityMarkDto
{
    public int PerformanceId { get; set; }
    public int MeetId { get; set; }
    public string MeetName { get; set; } = "";
    public DateTime MeetDate { get; set; }
    public int EventId { get; set; }
    public string EventName { get; set; } = "";
    public Gender EventGender { get; set; }
    public Environment Environment { get; set; }
    public bool IsRelay { get; set; }
    public double? TimeSeconds { get; set; }
    public double? DistanceInches { get; set; }
    /// <summary>The time run in the final, when rounds are on file. Places come from it, not from a faster prelim.</summary>
    public double? FinalSeconds { get; set; }
}

/// <summary>One athlete on one result: the athlete, or each relay leg.</summary>
public class QualityPersonDto
{
    public int PerformanceId { get; set; }
    public int AthleteId { get; set; }
    public string Name { get; set; } = "";
    public Gender Gender { get; set; }
    public int GraduationYear { get; set; }
}

/// <summary>One place. School is null for a place in the whole field.</summary>
public class QualityPlaceDto
{
    public int PerformanceId { get; set; }
    public string? School { get; set; }
    public int Place { get; set; }
}
