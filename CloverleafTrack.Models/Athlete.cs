using CloverleafTrack.Models.Enums;

namespace CloverleafTrack.Models;

public class Athlete
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public Gender Gender { get; set; }
    public int GraduationYear { get; set; }

    /// <summary>No source gives the class year, so it is the last season the athlete appears in.</summary>
    public bool GraduationYearIsEstimate { get; set; }

    public bool IsActive { get; set; }

    public List<Event> EventParticipations { get; set; } = new();
}