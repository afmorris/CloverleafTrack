using CloverleafTrack.ViewModels.Home;

namespace CloverleafTrack.ViewModels.Seasons;

/// <summary>The season wrap page. The poster and share card read <see cref="SeasonWrapViewModel"/> directly.</summary>
public class SeasonWrapPageViewModel
{
    public SeasonWrapViewModel Wrap { get; set; } = new();
    public string Label { get; set; } = string.Empty;
    public string Lede { get; set; } = string.Empty;
    public string? Note { get; set; }
    public List<HomeCountViewModel> Counts { get; set; } = new();
    public List<string> Summary { get; set; } = new();

    public string? RecordsNote { get; set; }
    public List<HomeRowViewModel> IndividualRecords { get; set; } = new();
    public List<HomeRowViewModel> RelayRecords { get; set; } = new();
    public string? JumpsNote { get; set; }
    public List<HomeRowViewModel> Jumps { get; set; } = new();
    public List<HomeRowViewModel> Points { get; set; } = new();
    public string? DualsNote { get; set; }
    public List<SeasonDualViewModel> Duals { get; set; } = new();

    public string? MeetsText { get; set; }
    public string? MeetsDetail { get; set; }
    public SeasonLinkViewModel? Previous { get; set; }
    public SeasonLinkViewModel? Next { get; set; }
}

public record SeasonLinkViewModel(string Href, string Label);

public record SeasonDualViewModel(string Href, string Opponent, string Date, string? Girls, string? Boys);
