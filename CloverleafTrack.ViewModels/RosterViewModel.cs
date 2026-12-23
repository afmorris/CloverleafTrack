using CloverleafTrack.Models.Enums;

namespace CloverleafTrack.ViewModels;

/// <summary>/roster: this year's team, listed under every event group each person has competed in.</summary>
public class RosterViewModel
{
    public List<RosterGroupViewModel> Groups { get; set; } = new();

    /// <summary>Distinct people, not rows: most athletes are listed in more than one group.</summary>
    public int AthleteCount { get; set; }
    /// <summary>False between seasons: freshmen are listed once they have a result.</summary>
    public bool HasFreshmen { get; set; }
    public int FormerAthleteCount { get; set; }
    public int? EarliestFormerClass { get; set; }
}

public class RosterGroupViewModel
{
    public EventCategory Category { get; set; }
    public string Name => Category.ToString();
    public string Key => Category.ToString().ToLowerInvariant();
    public List<RosterEntryViewModel> Athletes { get; set; } = new();
}

public class RosterEntryViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public Gender Gender { get; set; }

    /// <summary>"Fr", "So", "Jr" or "Sr"; empty when the class is unknown.</summary>
    public string ClassShort { get; set; } = string.Empty;

    /// <summary>Events in this group only, individual events before relays, no marks.</summary>
    public List<string> Events { get; set; } = new();
}

/// <summary>/roster/former: everyone no longer on the team, newest class first. Includes people who left before graduating.</summary>
public class FormerRosterViewModel
{
    public List<FormerClassViewModel> Classes { get; set; } = new();
    /// <summary>The class the page opens on: the latest to graduate, not the class of someone who left the team early.</summary>
    public int? DefaultClass { get; set; }
    public int AthleteCount => Classes.Sum(c => c.Athletes.Count);
    public int? EarliestClass => Classes.Count == 0 ? null : Classes.Min(c => c.Year);
}

public class FormerClassViewModel
{
    public int Year { get; set; }
    public List<FormerAthleteViewModel> Athletes { get; set; } = new();
}

public class FormerAthleteViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;

    /// <summary>Best individual event by percentile; null for someone who only ran relays.</summary>
    public string? MainEvent { get; set; }
}
