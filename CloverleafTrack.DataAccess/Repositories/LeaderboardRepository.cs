using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.DataAccess.Interfaces;
using Dapper;

namespace CloverleafTrack.DataAccess.Repositories;

public class LeaderboardRepository(IDbConnectionFactory connectionFactory) : ILeaderboardRepository
{
    public async Task<List<LeaderboardDto>> GetTopPerformancePerEventAsync()
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT 
                               e.Id as EventId,
                               e.Name as EventName,
                               e.EventType,
                               e.EventKey,
                               e.EventCategory,
                               e.EventCategorySortOrder,
                               e.SortOrder as EventSortOrder,
                               e.Gender,
                               e.Environment,
                               p.Id as PerformanceId,
                               p.TimeSeconds,
                               p.DistanceInches,
                               pp.Percentile,
                               a.Id as AthleteId,
                               a.FirstName as AthleteFirstName,
                               a.LastName as AthleteLastName,
                               CASE
                                     WHEN p.AthleteId IS NULL THEN
                                          -- For relays, concatenate all athlete names
                                          (SELECT STRING_AGG(a2.FirstName + ' ' + a2.LastName, '|~|')
                                          FROM PerformanceAthletes pa
                                          INNER JOIN Athletes a2 ON a2.Id = pa.AthleteId
                                          WHERE pa.PerformanceId = p.Id)
                                     ELSE
                                          ''
                               END as RelayName,
                               m.Date as MeetDate,
                               m.Name as MeetName,
                               m.SeasonId
                           FROM Events e
                           LEFT JOIN Leaderboards lb ON lb.EventId = e.Id AND lb.Rank = 1
                           -- Yard races are never ranked, so theirs is simply the best time on file.
                           LEFT JOIN Performances p ON p.Id = CASE WHEN e.IsLegacy = 0 THEN lb.PerformanceId ELSE
                                (SELECT TOP 1 y.Id
                                 FROM Performances y
                                 INNER JOIN Meets ym ON ym.Id = y.MeetId
                                 WHERE y.EventId = e.Id AND y.TimeSeconds IS NOT NULL
                                 ORDER BY y.TimeSeconds, ym.Date, y.Id) END
                           LEFT JOIN PerformancePercentiles pp ON pp.PerformanceId = p.Id
                           LEFT JOIN Athletes a ON a.Id = p.AthleteId
                           LEFT JOIN Meets m ON m.Id = p.MeetId
                           WHERE
                            e.EventCategory IS NOT NULL
                           ORDER BY
                            e.Gender,
                            e.Environment DESC,
                            e.EventCategorySortOrder,
                            e.SortOrder
                           """;

        var results = await connection.QueryAsync<LeaderboardDto>(sql);
        return results.ToList();
    }

    public async Task<List<LeaderboardPerformanceDto>> GetAllPerformancesForEventAsync(string eventKey)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT
                               e.Id as EventId,
                               e.Name as EventName,
                               e.EventKey,
                               e.Gender,
                               e.EventType,
                               e.Environment,
                               p.Id as PerformanceId,
                               p.TimeSeconds,
                               p.DistanceInches,
                               p.PersonalBest,
                               p.SchoolRecord,
                               a.Id as AthleteId,
                               a.FirstName as AthleteFirstName,
                               a.LastName as AthleteLastName,
                               CASE WHEN a.GraduationYearIsEstimate = 0 THEN a.GraduationYear END as GraduationYear,
                               ISNULL(a.IsActive, 0) as IsActive,
                               CASE
                                     WHEN p.AthleteId IS NULL THEN
                                          -- For relays, concatenate all athlete names
                                          (SELECT STRING_AGG(a2.FirstName + ' ' + a2.LastName, '|~|')
                                          FROM PerformanceAthletes pa
                                          INNER JOIN Athletes a2 ON a2.Id = pa.AthleteId
                                          WHERE pa.PerformanceId = p.Id)
                                     ELSE
                                          ''
                               END as RelayName,
                               m.Id as MeetId,
                               m.Name as MeetName,
                               m.Date as MeetDate,
                               m.SeasonId,
                               s.Name as SeasonName,
                               lb.Rank as AllTimeRank,
                               pp.Percentile,
                               ISNULL(es.EventMarkCount, 0) as EventMarkCount,
                               es.MedianValue,
                               es.Q1Value,
                               es.Q3Value
                           FROM Events e
                           INNER JOIN Performances p ON p.EventId = e.Id
                           LEFT JOIN Athletes a ON a.Id = p.AthleteId
                           LEFT JOIN Meets m ON m.Id = p.MeetId
                           LEFT JOIN Seasons s ON s.Id = m.SeasonId
                           LEFT JOIN Leaderboards lb ON lb.PerformanceId = p.Id
                           LEFT JOIN PerformancePercentiles pp ON pp.PerformanceId = p.Id
                           LEFT JOIN EventStatistics es ON es.EventId = e.Id
                           WHERE
                               e.EventKey = @EventKey
                               AND p.ResultStatus = 0
                           ORDER BY
                               -- For running events (time-based), order by time ascending (fastest first)
                               CASE WHEN p.TimeSeconds IS NOT NULL THEN p.TimeSeconds ELSE 999999 END ASC,
                               -- For field events (distance-based), order by distance descending (farthest first)
                               p.DistanceInches DESC,
                               m.Date DESC
                           """;

        var results = await connection.QueryAsync<LeaderboardPerformanceDto>(sql, new { EventKey = eventKey });
        return results.ToList();
    }

    public async Task<List<RelayMemberDto>> GetRelayMembersForEventAsync(string eventKey)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT
                               pa.PerformanceId,
                               a.Id as AthleteId,
                               a.FirstName,
                               a.LastName,
                               a.GraduationYear,
                               a.GraduationYearIsEstimate,
                               a.IsActive
                           FROM Events e
                           INNER JOIN Performances p ON p.EventId = e.Id
                           INNER JOIN PerformanceAthletes pa ON pa.PerformanceId = p.Id
                           INNER JOIN Athletes a ON a.Id = pa.AthleteId
                           WHERE e.EventKey = @EventKey AND p.ResultStatus = 0
                           ORDER BY pa.PerformanceId, pa.Id
                           """;

        return (await connection.QueryAsync<RelayMemberDto>(sql, new { EventKey = eventKey })).ToList();
    }

    public async Task<List<IndividualMarkDto>> GetIndividualMarksAsync(IReadOnlyCollection<int> athleteIds)
    {
        if (athleteIds.Count == 0) return [];
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT
                               p.AthleteId,
                               p.MeetId,
                               e.Name as EventName,
                               e.Environment,
                               p.TimeSeconds,
                               p.DistanceInches,
                               pp.Percentile,
                               lb.Rank as AllTimeRank
                           FROM Performances p
                           INNER JOIN Events e ON e.Id = p.EventId
                           LEFT JOIN PerformancePercentiles pp ON pp.PerformanceId = p.Id
                           LEFT JOIN Leaderboards lb ON lb.PerformanceId = p.Id
                           WHERE p.AthleteId IN @AthleteIds AND p.ResultStatus = 0
                           """;

        return (await connection.QueryAsync<IndividualMarkDto>(sql, new { AthleteIds = athleteIds })).ToList();
    }
}