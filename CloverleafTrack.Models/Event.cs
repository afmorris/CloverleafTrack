using CloverleafTrack.Models.Enums;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Models;

public class Event
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public EventType EventType { get; set; }
    public EventCategory? EventCategory { get; set; }
    public Gender? Gender { get; set; }
    public Environment Environment { get; set; }
    public int AthleteCount { get; set; }
    public int SortOrder { get; set; }
    public int EventCategorySortOrder { get; set; }
    /// <summary>A race in yards. Computed by the database from the name: never ranked, never a school record.</summary>
    public bool IsLegacy { get; set; }
}