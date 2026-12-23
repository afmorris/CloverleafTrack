using System.Web;
using CloverleafTrack.Models.Enums;
using Slugify;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Models;

public class Meet
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public Environment Environment { get; set; }
    public bool HandTimed { get; set; }
    
    public int LocationId { get; set; }
    public int SeasonId { get; set; }
    public MeetEntryStatus EntryStatus { get; set; }
    public MeetType MeetType { get; set; }
    public MeetLevel MeetLevel { get; set; } = MeetLevel.Varsity;
    public int? ScoringTemplateId { get; set; }

    /// <summary>Link to the official results when hosted externally (athletic.net, oh.milesplit.com, ...). Null when none.</summary>
    public string? OfficialResultsUrl { get; set; }

    public List<Performance> Performances { get; set; } = new();
    public Location Location { get; set; }
    public Season Season { get; set; }
    public List<MeetParticipant> Participants { get; set; } = new();
    public ScoringTemplate? ScoringTemplate { get; set; }

    public int PerformanceCount { get; set; }
    public int PRCount { get; set; }
    public int SchoolRecordCount { get; set; }
    public string? EntryNotes { get; set; } = string.Empty;

    public List<MeetTeamResult> TeamResults { get; set; } = new();

    public string Slug
    {
        get
        {
            var helper = new SlugHelper();
            return helper.GenerateSlug(Name);
        }
    }

    public string ResultsUrl => $"/meets/{Slug}";
}