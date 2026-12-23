using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.DataAccess.Dtos;

public class IndividualMarkDto
{
    public int AthleteId { get; set; }
    public int MeetId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public Environment Environment { get; set; }
    public double? TimeSeconds { get; set; }
    public double? DistanceInches { get; set; }
    public byte? Percentile { get; set; }
    public int? AllTimeRank { get; set; }
}
