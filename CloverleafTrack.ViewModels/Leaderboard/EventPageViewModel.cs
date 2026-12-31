using CloverleafTrack.Models.Enums;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.ViewModels.Leaderboard;

/// <summary>/events/{eventKey}: one event, one relay, or one field event relay. Built by EventPageBuilder.</summary>
public class EventPageViewModel
{
    public string EventName { get; set; } = string.Empty;
    public string EventKey { get; set; } = string.Empty;
    public Gender Gender { get; set; }
    public Environment Environment { get; set; }
    public string GenderLabel => Gender switch { Gender.Male => "Boys", Gender.Female => "Girls", Gender.Mixed => "Mixed", _ => "" };
    public bool IsRelay { get; set; }

    /// <summary>"Boys indoor 60M", "Girls 4x400M relay".</summary>
    public string Title { get; set; } = string.Empty;
    public string Lede { get; set; } = string.Empty;
    /// <summary>A race in yards has a best time on file, never a school record.</summary>
    public bool IsYardRace { get; set; }
    public string RecordLabel => IsYardRace ? "Best on file" : "School record";
    public EventRecordViewModel Record { get; set; } = new();
    public EventRecordViewModel? Previous { get; set; }

    /// <summary>Field event relays: the individual marks behind the total. Empty when they are not all on file.</summary>
    public List<RelaySumViewModel> AddsUp { get; set; } = [];
    public string? AddsUpNote { get; set; }

    public string? MembersTitle { get; set; }
    public string? MembersNote { get; set; }
    public List<RelayMemberViewModel> Members { get; set; } = [];

    /// <summary>The record team's other marks together.</summary>
    public EventListViewModel? Together { get; set; }
    public EventListViewModel? History { get; set; }
    public EventListViewModel Top { get; set; } = new();
    public EventListViewModel? Related { get; set; }

    /// <summary>Every mark, best first, for the table with filters. Empty when Top already lists them all.</summary>
    public List<EventMarkViewModel> All { get; set; } = [];
    public string AllTitle { get; set; } = string.Empty;
    /// <summary>"Best per person", or "Best per foursome".</summary>
    public string BestPerLabel { get; set; } = string.Empty;
}

public class EventRecordViewModel
{
    public string Mark { get; set; } = string.Empty;
    /// <summary>Full names.</summary>
    public List<string> Holders { get; set; } = [];
    public string HolderLine { get; set; } = string.Empty;
    public string When { get; set; } = string.Empty;
    public string? Note { get; set; }
    /// <summary>"About 53.8 for 400M" on a race in yards.</summary>
    public string? YardNote { get; set; }
    public int Year { get; set; }
}

public class EventListViewModel
{
    public string Title { get; set; } = string.Empty;
    public string? Note { get; set; }
    public List<EventRowViewModel> Rows { get; set; } = [];
}

public class EventRowViewModel
{
    public string Href { get; set; } = string.Empty;
    public int? Rank { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool OnTeamNow { get; set; }
    public string Detail { get; set; } = string.Empty;
    public string Mark { get; set; } = string.Empty;
    public string? Note { get; set; }
    /// <summary>The note is an achievement (green), not just a year or a gap.</summary>
    public bool NoteIsAchievement { get; set; }
}

public class RelaySumViewModel
{
    public int Year { get; set; }
    public string Total { get; set; } = string.Empty;
    public bool IsRecord { get; set; }
    /// <summary>Bar width against the record, 0 to 100.</summary>
    public double Width { get; set; }
    public List<RelayLegViewModel> Legs { get; set; } = [];
}

public record RelayLegViewModel(string Name, string Mark, double Inches);

public class RelayMemberViewModel
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    /// <summary>Null when the athlete has no individual mark on file.</summary>
    public string? Mark { get; set; }
    public string? MarkLabel { get; set; }
    public string? Rank { get; set; }
}

public class EventMarkViewModel
{
    public int Rank { get; set; }
    /// <summary>Same for every mark by one athlete, or by the same relay team.</summary>
    public int Who { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string? Class { get; set; }
    public string Season { get; set; } = string.Empty;
    public string When { get; set; } = string.Empty;
    public string? MeetName { get; set; }
    public string MeetSlug { get; set; } = string.Empty;
    public string Mark { get; set; } = string.Empty;
}
