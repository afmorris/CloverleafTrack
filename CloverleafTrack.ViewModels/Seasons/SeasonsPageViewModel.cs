namespace CloverleafTrack.ViewModels.Seasons;

public class SeasonsPageViewModel
{
    public string Lede { get; set; } = string.Empty;
    /// <summary>The newest three, as cards.</summary>
    public List<SeasonRowViewModel> Latest { get; set; } = new();
    public List<SeasonRowViewModel> Earlier { get; set; } = new();
    /// <summary>Behind a "Show more" button. Still in the HTML, for the static export and search engines.</summary>
    public List<SeasonRowViewModel> Rest { get; set; } = new();
}

public class SeasonRowViewModel
{
    public string Href { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    /// <summary>"25 meets", or "9 meets scheduled" before the first results.</summary>
    public string Meets { get; set; } = string.Empty;
    public string? SchoolRecords { get; set; }

    /// <summary>The big number on a card: personal records, or marks for a season whose personal records can't be counted.</summary>
    public string? Number { get; set; }
    public string? NumberLabel { get; set; }
    /// <summary>The number against the biggest of the cards, 0 to 100.</summary>
    public int Share { get; set; }
}
