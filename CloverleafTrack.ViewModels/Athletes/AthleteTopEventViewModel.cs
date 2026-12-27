using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.ViewModels.Athletes;

public class AthleteTopEventViewModel
{
    public string EventName { get; set; } = string.Empty;
    /// <summary>The event as the pages write it: "Indoor 800M", or "800M" outdoors.</summary>
    public string Label { get; set; } = string.Empty;
    public string Performance { get; set; } = string.Empty;
    public int? AllTimeRank { get; set; }
    public Environment Environment { get; set; }
}