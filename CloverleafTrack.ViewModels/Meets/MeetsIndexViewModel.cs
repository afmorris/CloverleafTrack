namespace CloverleafTrack.ViewModels.Meets;

/// <summary>Every meet by season. The Meets page (through MeetsPageBuilder) and the search index are built from it.</summary>
public class MeetsIndexViewModel
{
    public int TotalMeets { get; set; }
    public int TotalSeasons { get; set; }

    /// <summary>Meets today or later. The calendar link only shows when there are some.</summary>
    public int UpcomingMeets { get; set; }

    /// <summary>Newest season first.</summary>
    public List<SeasonMeetsViewModel> Seasons { get; set; } = new();
}
