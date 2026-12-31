using CloverleafTrack.ViewModels.Athletes;

namespace CloverleafTrack.ViewModels.Meets;

public class MeetPageViewModel
{
    public MeetDetailsViewModel Details { get; set; } = new();
    public string Heading { get; set; } = string.Empty;
    public string Lede { get; set; } = string.Empty;

    /// <summary>"May 16, 2026, at Woodridge High School in Peninsula." Null when the meet is not on file.</summary>
    public string? WhenAndWhere { get; set; }

    /// <summary>"athletic.net", for the official results link.</summary>
    /// <summary>Text for the link to the meet's page on another site; null when there is no link.</summary>
    public string? OfficialLinkText { get; set; }

    /// <summary>Records since broken count too.</summary>
    public int SchoolRecords { get; set; }
    public int TopTens { get; set; }
    /// <summary>Zero for older meets, where the data would inflate it.</summary>
    public int PersonalRecords { get; set; }
    public int Marks { get; set; }
    public List<MeetResultViewModel> Best { get; set; } = new();
    public string? SeriesNote { get; set; }
    public List<MeetTeamViewModel> Teams { get; set; } = new();
    public MeetStrengthViewModel? Strength { get; set; }
    public List<MeetSourceViewModel> Sources { get; set; } = new();
}

/// <summary>A newspaper page or results sheet the results were taken from.</summary>
public class MeetSourceViewModel
{
    public string Name { get; set; } = string.Empty;
    /// <summary>"April 24, 1974, page 16"</summary>
    public string? Issue { get; set; }
    /// <summary>"The Lodi Advertiser, April 24, 1974", for the link under the title.</summary>
    public string Short { get; set; } = string.Empty;
    public string? Headline { get; set; }
    public string? Covers { get; set; }
    public string? Url { get; set; }
    /// <summary>"See the page at Medina County District Library"</summary>
    public string? LinkText { get; set; }
    public string? ImagePath { get; set; }
    public int? ImageWidth { get; set; }
    public int? ImageHeight { get; set; }
}

public class MeetTeamViewModel
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<MeetGroupViewModel> Groups { get; set; } = new();
}

public class MeetGroupViewModel
{
    public string Title { get; set; } = string.Empty;
    public int PhoneOrder { get; set; }
    public bool IsLeftColumn { get; set; }
    public List<MeetResultViewModel> Results { get; set; } = new();
}

public class MeetResultViewModel
{
    public int PerformanceId { get; set; }
    /// <summary>A school record, even if it has been broken since.</summary>
    public bool IsRecord { get; set; }
    public bool IsPersonalRecord { get; set; }
    public List<MeetPersonViewModel> People { get; set; } = new();
    public string Event { get; set; } = string.Empty;
    public string EventHref { get; set; } = string.Empty;

    /// <summary>Follows the event name: "third place", or a place against each school.</summary>
    public string? Detail { get; set; }

    /// <summary>The mark, or what happened when there is none ("Did not finish").</summary>
    public string Mark { get; set; } = string.Empty;
    public bool HasMark { get; set; }

    /// <summary>Records, PRs and all-time places: the part shown in green.</summary>
    public string? Achievement { get; set; }
    public string? Place { get; set; }
    public List<SeriesItemViewModel> Series { get; set; } = new();
    public bool SeriesIsAttempts { get; set; }
}

public record MeetPersonViewModel(string Name, string Slug);

public class MeetStrengthViewModel
{
    public int Score { get; set; }
    public List<string> Explanation { get; set; } = new();
}
