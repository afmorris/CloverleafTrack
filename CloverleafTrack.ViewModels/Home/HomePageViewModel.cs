using CloverleafTrack.ViewModels.Meets;

namespace CloverleafTrack.ViewModels.Home;

/// <summary>
/// One layout, two moods: right after a meet it is about that meet, otherwise it is about what comes next and the last season.
/// Sections without anything to show are left out.
/// </summary>
public class HomePageViewModel
{
    public string Heading { get; set; } = string.Empty;
    public string? Lede { get; set; }
    /// <summary>The main button.</summary>
    public string? ActionHref { get; set; }
    public string? ActionText { get; set; }
    public string? CountsTitle { get; set; }
    public List<HomeCountViewModel> Counts { get; set; } = new();
    /// <summary>For search engines and link previews.</summary>
    public string Description { get; set; } = string.Empty;

    // After a meet
    public List<MeetResultViewModel> Best { get; set; } = new();
    public List<MeetResultViewModel> PersonalRecords { get; set; } = new();
    public string? PersonalRecordsNote { get; set; }

    // Between meets, and after a meet with little to list
    public List<HomeRowViewModel> Records { get; set; } = new();
    public string RecordsTitle { get; set; } = "Records that fell";
    public string? RecordsNote { get; set; }
    public List<HomeRowViewModel> Returning { get; set; } = new();

    public List<MeetRowViewModel> Upcoming { get; set; } = new();
}

public record HomeCountViewModel(string Number, string Label, bool IsRecord = false);

public class HomeRowViewModel
{
    public string Href { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string Mark { get; set; } = string.Empty;
    public string? Achievement { get; set; }
}
