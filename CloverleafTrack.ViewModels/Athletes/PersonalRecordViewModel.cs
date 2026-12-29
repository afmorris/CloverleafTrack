using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.ViewModels.Athletes;

public class PersonalRecordViewModel
{
    public int EventId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public string Performance { get; set; } = string.Empty;
    /// <summary>"about 53.8 for 400M" on a race in yards.</summary>
    public string? YardNote { get; set; }
    public Environment Environment { get; set; }
    public DateTime Date { get; set; }
    public string MeetName { get; set; } = string.Empty;
    public int? AllTimeRank { get; set; }
    public byte? Percentile { get; set; }
    public int? EventMarkCount { get; set; }
    public int EventCategorySortOrder { get; set; }
    public int EventSortOrder { get; set; }
    public bool IsSchoolRecord { get; set; }
    public string? RelayAthletes { get; set; }
    public bool IsRelay => RelayAthletes != null;
    public string[] RelayMembers => RelayAthletes?.Split("|~|") ?? Array.Empty<string>();
}