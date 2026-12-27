namespace CloverleafTrack.ViewModels.Admin.DataQuality;

public class DataQualityViewModel
{
    public List<DataQualityCheckViewModel> Checks { get; set; } = [];
}

/// <summary>One check: what it looks for, and what it found.</summary>
public class DataQualityCheckViewModel
{
    public string Title { get; set; } = "";
    public string Explanation { get; set; } = "";
    public List<DataQualityFindingViewModel> Findings { get; set; } = [];
}

/// <summary>Href opens the admin page where a person can look at it, and fix it if it is wrong.</summary>
public record DataQualityFindingViewModel(string What, string Detail, string Href);
