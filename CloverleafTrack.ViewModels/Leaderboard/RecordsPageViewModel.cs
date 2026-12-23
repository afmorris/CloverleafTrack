namespace CloverleafTrack.ViewModels.Leaderboard;

/// <summary>/events: the school record in every event and relay. Built by RecordsPageBuilder.</summary>
public class RecordsPageViewModel
{
    public string Lede { get; set; } = string.Empty;

    /// <summary>Boys and girls, outdoor and indoor. A view without any records is left out.</summary>
    public List<RecordsViewViewModel> Views { get; set; } = [];

    /// <summary>Every group that appears in any view, in phone order.</summary>
    public List<RecordsGroupViewModel> Groups { get; set; } = [];
}

public class RecordsViewViewModel
{
    /// <summary>"boys" or "girls".</summary>
    public string Team { get; set; } = string.Empty;
    /// <summary>"outdoor" or "indoor".</summary>
    public string Season { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<RecordsGroupViewModel> Groups { get; set; } = [];
}

public class RecordsGroupViewModel
{
    public string Key { get; set; } = string.Empty;
    /// <summary>Position on a phone, where the two columns become one.</summary>
    public int PhoneOrder { get; set; }
    public bool IsLeftColumn { get; set; }
    public EventListViewModel List { get; set; } = new();
}
