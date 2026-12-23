using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.ViewModels.Athletes;

public class EventPerformanceGroupViewModel
{
    public int EventId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public int EventSortOrder { get; set; }
    public bool IsRelay { get; set; }
    /// <summary>Every mark on file for the event, by anyone. Null when only a no-mark result is known.</summary>
    public int? EventMarkCount { get; set; }
    public double? MedianValue { get; set; }
    public Environment Environment { get; set; }
    public string PersonalRecordPerformance { get; set; } = string.Empty;
    public DateTime PersonalRecordDate { get; set; }
    public int EventCategorySortOrder { get; set; }
    /// <summary>True for field/jump/throw events (higher RawValue = better). False for running events (lower = better).</summary>
    public bool IsFieldEvent { get; set; }
    /// <summary>Raw value of the season best (DistanceInches for field, TimeSeconds for running). Used for Δ-to-PR column.</summary>
    public double? PersonalRecordRawValue { get; set; }
    public List<IndividualPerformanceViewModel> Performances { get; set; } = new();
}