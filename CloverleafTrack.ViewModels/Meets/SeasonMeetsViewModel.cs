namespace CloverleafTrack.ViewModels.Meets;

public class SeasonMeetsViewModel
{
    public string SeasonName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int TotalPRs { get; set; }

    /// <summary>Events whose record fell, however many times, as on the season wrap. The meets' own counts can add up to more.</summary>
    public int SchoolRecordEvents { get; set; }

    /// <summary>Oldest first.</summary>
    public List<MeetListItemViewModel> Meets { get; set; } = new();
}
