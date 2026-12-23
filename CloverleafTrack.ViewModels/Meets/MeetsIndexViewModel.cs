namespace CloverleafTrack.ViewModels.Meets;

public class MeetsIndexViewModel
{
    // Overall stats
    public int TotalMeets { get; set; }
    public int TotalPRs { get; set; }
    public int TotalSchoolRecords { get; set; }
    public int TotalSeasons { get; set; }

    /// <summary>Meets today or later. The calendar link only shows when there are some.</summary>
    public int UpcomingMeets { get; set; }
    
    // Meets grouped by season
    public List<SeasonMeetsViewModel> Seasons { get; set; } = new();
}