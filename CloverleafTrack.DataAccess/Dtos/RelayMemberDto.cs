namespace CloverleafTrack.DataAccess.Dtos;

public class RelayMemberDto
{
    public int PerformanceId { get; set; }
    public int AthleteId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public int GraduationYear { get; set; }
    public bool GraduationYearIsEstimate { get; set; }
    public bool IsActive { get; set; }
}
