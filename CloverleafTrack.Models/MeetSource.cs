namespace CloverleafTrack.Models;

/// <summary>Where a meet's results came from: a newspaper page, a results sheet.</summary>
public class MeetSource
{
    public int Id { get; set; }
    public int MeetId { get; set; }
    public int SortOrder { get; set; }
    public string Publication { get; set; } = string.Empty;
    public DateTime? PublishedOn { get; set; }
    public string? Page { get; set; }
    public string? Headline { get; set; }

    /// <summary>In our own words: what was printed, what was not, and what was left out.</summary>
    public string? Covers { get; set; }
    public string? Url { get; set; }
    public string? HeldBy { get; set; }

    /// <summary>Path of the clipping under wwwroot. Null when only the link can be shown.</summary>
    public string? ImagePath { get; set; }
    public int? ImageWidth { get; set; }
    public int? ImageHeight { get; set; }
}
