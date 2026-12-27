using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.DataAccess.Interfaces;
using Dapper;

namespace CloverleafTrack.DataAccess.Repositories;

/// <summary>Read-only input for /Admin/DataQuality. It has no writes on purpose: the report never fixes anything.</summary>
public class DataQualityRepository(IDbConnectionFactory connectionFactory) : IDataQualityRepository
{
    private const string Sql = @"
        SELECT p.Id AS PerformanceId, p.MeetId, m.Name AS MeetName, m.[Date] AS MeetDate, p.EventId, e.Name AS EventName, e.Gender AS EventGender, e.Environment,
               CAST(CASE WHEN p.AthleteId IS NULL THEN 1 ELSE 0 END AS BIT) AS IsRelay, p.TimeSeconds, p.DistanceInches, r.TimeSeconds AS FinalSeconds
        FROM Performances p
        INNER JOIN Meets m ON m.Id = p.MeetId
        INNER JOIN Events e ON e.Id = p.EventId
        LEFT JOIN PerformanceRounds r ON r.PerformanceId = p.Id AND r.Round = 3;

        SELECT l.PerformanceId, a.Id AS AthleteId, a.FirstName + ' ' + a.LastName AS Name, a.Gender, a.GraduationYear
        FROM (SELECT Id AS PerformanceId, AthleteId FROM Performances WHERE AthleteId IS NOT NULL
              UNION ALL
              SELECT pa.PerformanceId, pa.AthleteId FROM PerformanceAthletes pa INNER JOIN Performances p ON p.Id = pa.PerformanceId WHERE p.AthleteId IS NULL) l
        INNER JOIN Athletes a ON a.Id = l.AthleteId;

        SELECT mp.PerformanceId, s.Name AS School, mp.Place
        FROM MeetPlacings mp
        LEFT JOIN MeetParticipants t ON t.Id = mp.MeetParticipantId
        LEFT JOIN Schools s ON s.Id = t.SchoolId;";

    public async Task<DataQualityDto> GetAsync()
    {
        using var connection = connectionFactory.CreateConnection();
        using var results = await connection.QueryMultipleAsync(Sql);
        return new DataQualityDto
        {
            Marks = (await results.ReadAsync<QualityMarkDto>()).ToList(),
            People = (await results.ReadAsync<QualityPersonDto>()).ToList(),
            Places = (await results.ReadAsync<QualityPlaceDto>()).ToList()
        };
    }
}
