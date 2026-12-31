using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.DataAccess.Interfaces;
using Dapper;

namespace CloverleafTrack.DataAccess.Repositories;

public class SeasonWrapRepository(IDbConnectionFactory connectionFactory) : ISeasonWrapRepository
{
    public async Task<List<int>> GetSeasonIdsWithMarksAsync()
    {
        using var connection = connectionFactory.CreateConnection();
        const string sql = """
                           SELECT DISTINCT m.SeasonId
                           FROM Performances p
                           INNER JOIN Meets m ON m.Id = p.MeetId
                           WHERE p.ResultStatus = 0
                           """;
        return (await connection.QueryAsync<int>(sql)).ToList();
    }

    public async Task<List<SeasonWrapMarkDto>> GetMarksAsync(int seasonId)
    {
        using var connection = connectionFactory.CreateConnection();
        const string sql = """
                           SELECT
                               p.Id AS PerformanceId,
                               p.AthleteId,
                               a.FirstName AS AthleteFirstName,
                               a.LastName AS AthleteLastName,
                               CASE WHEN a.GraduationYearIsEstimate = 0 THEN a.GraduationYear END AS GraduationYear,
                               (SELECT STRING_AGG(a2.FirstName + ' ' + a2.LastName, '|~|') WITHIN GROUP (ORDER BY pa.Id)
                                FROM PerformanceAthletes pa
                                INNER JOIN Athletes a2 ON a2.Id = pa.AthleteId
                                WHERE pa.PerformanceId = p.Id AND p.AthleteId IS NULL) AS RelayAthletes,
                               e.Id AS EventId,
                               e.Name AS EventName,
                               e.EventKey,
                               e.Gender AS EventGender,
                               e.Environment,
                               e.EventType,
                               p.TimeSeconds,
                               p.DistanceInches,
                               p.PRAtTime,
                               p.PreviousBest,
                               p.SRAtTime,
                               CAST(CASE WHEN p.SRAtTime = 1 AND EXISTS (SELECT 1
                                                                         FROM Performances q
                                                                         INNER JOIN Meets qm ON qm.Id = q.MeetId
                                                                         WHERE q.EventId = p.EventId AND q.ResultStatus = 0 AND qm.Date < m.Date)
                                    THEN 1 ELSE 0 END AS BIT) AS BrokeRecord,
                               (SELECT MIN(lb.Rank) FROM Leaderboards lb WHERE lb.PerformanceId = p.Id) AS AllTimeRank,
                               (SELECT pp.Percentile FROM PerformancePercentiles pp WHERE pp.PerformanceId = p.Id) AS Percentile,
                               m.Id AS MeetId,
                               m.Name AS MeetName,
                               m.Date AS MeetDate,
                               m.MeetType
                           FROM Performances p
                           INNER JOIN Events e ON e.Id = p.EventId
                           INNER JOIN Meets m ON m.Id = p.MeetId
                           LEFT JOIN Athletes a ON a.Id = p.AthleteId
                           WHERE m.SeasonId = @SeasonId
                             AND p.ResultStatus = 0
                           ORDER BY m.Date, p.Id
                           """;
        return (await connection.QueryAsync<SeasonWrapMarkDto>(sql, new { SeasonId = seasonId })).ToList();
    }

    public async Task<List<SeasonWrapPriorBestDto>> GetPriorBestsAsync(int seasonId, DateTime seasonStart)
    {
        using var connection = connectionFactory.CreateConnection();
        // A subquery (not IN @ids): the athlete list can be large and Dapper expands a list into one parameter per element.
        const string sql = """
                           SELECT p.AthleteId, p.EventId, MIN(p.TimeSeconds) AS BestTime, MAX(p.DistanceInches) AS BestDistance
                           FROM Performances p
                           INNER JOIN Meets m ON m.Id = p.MeetId
                           WHERE p.ResultStatus = 0
                             AND p.AthleteId IS NOT NULL
                             AND m.Date < @SeasonStart
                             AND p.AthleteId IN (SELECT p2.AthleteId
                                                 FROM Performances p2
                                                 INNER JOIN Meets m2 ON m2.Id = p2.MeetId
                                                 WHERE m2.SeasonId = @SeasonId AND p2.AthleteId IS NOT NULL)
                           GROUP BY p.AthleteId, p.EventId
                           """;
        return (await connection.QueryAsync<SeasonWrapPriorBestDto>(sql, new { SeasonId = seasonId, SeasonStart = seasonStart })).ToList();
    }

    public async Task<List<SeasonPlaceDto>> GetStatePlacesAsync(int seasonId)
    {
        using var connection = connectionFactory.CreateConnection();
        // Only a first cut by name: the page decides which meets are State. A place against one school (MeetParticipantId) is not a place in the meet.
        const string sql = """
                           SELECT m.Name AS MeetName, e.Name AS EventName, e.Gender, e.Environment, pl.Place
                           FROM MeetPlacings pl
                           INNER JOIN Performances p ON p.Id = pl.PerformanceId
                           INNER JOIN Meets m ON m.Id = p.MeetId
                           INNER JOIN Events e ON e.Id = p.EventId
                           WHERE m.SeasonId = @SeasonId
                             AND m.Name LIKE '%State%'
                             AND pl.MeetParticipantId IS NULL
                           ORDER BY pl.Place, e.SortOrder, p.Id
                           """;
        return (await connection.QueryAsync<SeasonPlaceDto>(sql, new { SeasonId = seasonId })).ToList();
    }

    public async Task<List<SeasonWrapTeamResultDto>> GetTeamResultsAsync(int seasonId)
    {
        using var connection = connectionFactory.CreateConnection();
        const string sql = """
                           SELECT
                               t.MeetId,
                               m.Name AS MeetName,
                               m.Date AS MeetDate,
                               m.MeetType,
                               t.Gender,
                               s.Name AS OpponentName,
                               t.OurScore,
                               t.OpponentScore
                           FROM MeetTeamResults t
                           INNER JOIN Meets m ON m.Id = t.MeetId
                           LEFT JOIN MeetParticipants mp ON mp.Id = t.OpponentMeetParticipantId
                           LEFT JOIN Schools s ON s.Id = mp.SchoolId
                           WHERE m.SeasonId = @SeasonId
                             AND t.Deleted = 0
                             AND t.OurScore IS NOT NULL
                             AND t.OpponentScore IS NOT NULL
                             AND m.MeetType IN (1, 2)
                           ORDER BY m.Date, t.Gender, s.Name
                           """;
        return (await connection.QueryAsync<SeasonWrapTeamResultDto>(sql, new { SeasonId = seasonId })).ToList();
    }
}
