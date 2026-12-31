using CloverleafTrack.ViewModels.Shared;

namespace CloverleafTrack.ViewModels.Athletes;

/// <summary>What the athlete page shows, worked out by AthletePageBuilder from <see cref="AthleteDetailsViewModel"/>.</summary>
public class AthletePageViewModel
{
    public AthleteDetailsViewModel Details { get; set; } = new();
    public string Lede { get; set; } = string.Empty;
    public List<AthleteHeroStatViewModel> Hero { get; set; } = new();

    /// <summary>Every event the athlete has a result in, the one with the most meets first.</summary>
    public List<AthleteEventViewModel> Events { get; set; } = new();

    public List<AthleteBestsViewModel> Bests { get; set; } = new();
    public string? SeasonName { get; set; }
    public List<AthleteMeetViewModel> SeasonMeets { get; set; } = new();
    public bool SeasonHasUnrecordedAttempts => SeasonMeets.SelectMany(m => m.Marks).Any(m => m.Series.Any(s => s.IsUnrecorded));
}

public class AthleteHeroStatViewModel
{
    public string Value { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public bool IsSchoolRecord { get; set; }
}

public class AthleteEventViewModel
{
    public int EventId { get; set; }
    public string EventKey { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public bool IsFieldEvent { get; set; }
    public string? Best { get; set; }

    /// <summary>Newest first, one per meet.</summary>
    public List<AthleteResultViewModel> Results { get; set; } = new();

    /// <summary>Null with fewer than two marks: one dot shows nothing.</summary>
    public ProgressChartViewModel? WideChart { get; set; }
    public ProgressChartViewModel? NarrowChart { get; set; }
}

/// <summary>One event at one meet.</summary>
public class AthleteResultViewModel
{
    public string EventLabel { get; set; } = string.Empty;
    public string Mark { get; set; } = string.Empty;

    /// <summary>Spelled out when the result has no mark: "Disqualified". Null otherwise.</summary>
    public string? NoMarkReason { get; set; }
    /// <summary>The place is all that's on file, so it stands where the mark would be.</summary>
    public bool IsPlaceOnly { get; set; }
    public bool IsBest { get; set; }
    public bool IsSchoolRecord { get; set; }
    /// <summary>"May 23, 2026", or just "1986" when the meet isn't known.</summary>
    public string When { get; set; } = string.Empty;

    /// <summary>Null when the meet isn't known.</summary>
    public string? MeetName { get; set; }
    public string MeetSlug { get; set; } = string.Empty;
    public List<AthleteTeammateViewModel> Teammates { get; set; } = new();
    public List<SeriesItemViewModel> Series { get; set; } = new();

    /// <summary>True for throws and jumps, which line up in columns; rounds and bars have labels and wrap.</summary>
    public bool SeriesIsAttempts { get; set; }
}

public class AthleteTeammateViewModel
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
}

public class SeriesItemViewModel
{
    public string Text { get; set; } = string.Empty;
    public bool IsBest { get; set; }

    /// <summary>The athlete threw or jumped but nobody has the mark. Not a foul.</summary>
    public bool IsUnrecorded { get; set; }
}

public class AthleteBestsViewModel
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public List<AthleteBestViewModel> Rows { get; set; } = new();
}

public class AthleteBestViewModel
{
    public string EventKey { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string Mark { get; set; } = string.Empty;
    public string? Note { get; set; }
    public bool IsSchoolRecord { get; set; }
    public int? AllTimeRank { get; set; }

    /// <summary>The note is an achievement (green), not just a date.</summary>
    public bool NoteIsAchievement { get; set; }
}

public class AthleteMeetViewModel
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string When { get; set; } = string.Empty;
    public bool IsIndoor { get; set; }
    public List<AthleteResultViewModel> Marks { get; set; } = new();
}

/// <summary>A line chart with every coordinate already worked out by ProgressChartBuilder. The view only draws it.</summary>
public class ProgressChartViewModel
{
    public double Width { get; set; }
    public double Height { get; set; }
    public List<ProgressPointViewModel> Points { get; set; } = new();
    public List<ProgressTickViewModel> Ticks { get; set; } = new();
    public List<ProgressTickViewModel> Years { get; set; } = new();

    /// <summary>One "x,y x,y" line per school year; a single-point year has none.</summary>
    public List<string> Lines { get; set; } = new();
    public double? MedianY { get; set; }
    public string? MedianLabel { get; set; }
    public bool MedianLabelAtRight { get; set; }
}

public class ProgressPointViewModel
{
    public double X { get; set; }
    public double Y { get; set; }
    public string Label { get; set; } = string.Empty;
    public bool IsBest { get; set; }
}

public class ProgressTickViewModel
{
    public double Position { get; set; }
    public string Label { get; set; } = string.Empty;
}
