namespace CloverleafTrack.ViewModels.Meets;

/// <summary>Every season's meets. All of them are in the HTML; views.js shows one season at a time.</summary>
public class MeetsPageViewModel
{
    public string Lede { get; set; } = string.Empty;
    public int UpcomingMeets { get; set; }
    public int? FirstYear { get; set; }
    public List<MeetsSeasonViewModel> Seasons { get; set; } = new();
}

public class MeetsSeasonViewModel
{
    /// <summary>"2025-2026": the season's address, and this list's id on the page.</summary>
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string? PersonalRecords { get; set; }
    public string? SchoolRecords { get; set; }
    public string MeetCount { get; set; } = string.Empty;
    public List<MeetsMonthViewModel> Months { get; set; } = new();
}

public class MeetsMonthViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;

    /// <summary>"Indoor" or "Outdoor", on the first list of each. Null on the rest, and in a season without indoor meets.</summary>
    public string? Group { get; set; }
    public string? GroupNote { get; set; }

    /// <summary>The heading above already says it: nothing in this half of the season has been held yet.</summary>
    public bool HideTitle { get; set; }

    /// <summary>The phone jump link: the month, or which half of the season it is.</summary>
    public string Jump { get; set; } = string.Empty;
    public List<MeetRowViewModel> Meets { get; set; } = new();
}

public class MeetRowViewModel
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Day { get; set; }
    public string? Detail { get; set; }
    public string? SchoolRecords { get; set; }
    public string? PersonalRecords { get; set; }
}
