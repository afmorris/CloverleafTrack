using CloverleafTrack.ViewModels.Home;

namespace CloverleafTrack.ViewModels.Athletes;

/// <summary>The career wrap page. The poster reads <see cref="AthleteWrapViewModel"/> directly.</summary>
public class AthleteWrapPageViewModel
{
    public AthleteWrapViewModel Wrap { get; set; } = new();
    public string Lede { get; set; } = string.Empty;
    /// <summary>"Class of 2026, 2022–23 to 2025–26."</summary>
    public string? When { get; set; }
    public string? Note { get; set; }
    public List<HomeCountViewModel> Counts { get; set; } = new();
    public List<AthleteWrapListViewModel> Bests { get; set; } = new();
    public List<HomeRowViewModel> Improvements { get; set; } = new();
    /// <summary>Oldest first: a career reads forwards.</summary>
    public List<HomeRowViewModel> Seasons { get; set; } = new();
}

public record AthleteWrapListViewModel(string Title, string Subtitle, List<HomeRowViewModel> Rows);
