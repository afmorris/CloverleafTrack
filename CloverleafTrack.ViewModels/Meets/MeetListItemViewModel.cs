namespace CloverleafTrack.ViewModels.Meets;

public class MeetListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public bool Indoor { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public string LocationCity { get; set; } = string.Empty;
    public string LocationState { get; set; } = string.Empty;

    public int PerformanceCount { get; set; }
    public int PRCount { get; set; }
    public int SchoolRecordCount { get; set; }

    public TeamResultViewModel? TeamResult { get; set; }
}
