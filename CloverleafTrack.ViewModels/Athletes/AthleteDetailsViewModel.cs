using CloverleafTrack.Models.Enums;

namespace CloverleafTrack.ViewModels.Athletes;

public class AthleteDetailsViewModel
{
    public int AthleteId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}";
    public int GraduationYear { get; set; }
    /// <summary>No source gives the class year, so it is the last season with results. Never use it to work out a grade.</summary>
    public bool GraduationYearIsEstimate { get; set; }
    public int? KnownGraduationYear => GraduationYearIsEstimate ? null : GraduationYear;
    /// <summary>"Class of 2026", or "Class of 1974 (estimated)".</summary>
    public string ClassOf => $"Class of {GraduationYear}{(GraduationYearIsEstimate ? " (estimated)" : "")}";
    public Gender Gender { get; set; }
    public string Class { get; set; } = string.Empty;

    // Hero Stats
    public AthleteTopEventViewModel? TopSprintEvent { get; set; }
    public AthleteTopEventViewModel? TopFieldEvent { get; set; }
    /// <summary>Individual marks that were the athlete's best when set, from 2020-21 on (all results are on file from then).</summary>
    public int TotalPRs { get; set; }
    public int TotalSchoolRecords { get; set; }
    
    // Personal Records
    public List<PersonalRecordViewModel> PersonalRecords { get; set; } = new();
    
    // Season Performance
    public List<SeasonPerformanceViewModel> Seasons { get; set; } = new();

    // Career Progression (issue #26) — one chart per event the athlete has performances in.
    // Never hidden by default; this is the page's "payoff artifact."
    public List<CareerChartViewModel> CareerCharts { get; set; } = new();
}