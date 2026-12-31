using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.DataAccess.Interfaces;
using CloverleafTrack.Models;
using CloverleafTrack.Models.Helpers;
using Dapper;
using Slugify;

namespace CloverleafTrack.DataAccess.Repositories;

public class AthleteRepository(IDbConnectionFactory connectionFactory) : IAthleteRepository
{
    public async Task<List<Athlete>> GetAllAsync()
    {
        using var connection = connectionFactory.CreateConnection();
        var sql = "SELECT * FROM Athletes";
        var athletes = await connection.QueryAsync<Athlete>(sql);
        return athletes.ToList();
    }

    public async Task<Athlete?> GetByIdAsync(int id)
    {
        using var connection = connectionFactory.CreateConnection();
        var sql = "SELECT * FROM Athletes WHERE Id = @Id";
        return await connection.QuerySingleOrDefaultAsync<Athlete>(sql, new { Id = id });
    }

    public async Task<List<AthleteEventParticipation>> GetAllWithPerformancesAsync()
    {
        using var connection = connectionFactory.CreateConnection();

        var sql = @"
SELECT
    a.Id, a.FirstName, a.LastName, a.GraduationYear, a.Gender, a.IsActive,
    e.Id AS EventId, e.Id, e.Name, e.EventCategory, e.EventType, e.Environment, e.SortOrder,
    p.Id AS PerformanceId, p.Id, p.DistanceInches, p.TimeSeconds,
    (SELECT pp.Percentile FROM PerformancePercentiles pp WHERE pp.PerformanceId = p.Id) AS Percentile,
    se.StartDate AS SeasonStartDate, se.Name AS SeasonName
FROM Athletes a
INNER JOIN Performances p ON p.AthleteId = a.Id AND p.ResultStatus IN (0, 5)
INNER JOIN Events e ON e.Id = p.EventId
INNER JOIN Meets m ON m.Id = p.MeetId
INNER JOIN Seasons se ON se.Id = m.SeasonId

UNION ALL

SELECT
    a.Id, a.FirstName, a.LastName, a.GraduationYear, a.Gender, a.IsActive,
    e.Id AS EventId, e.Id, e.Name, e.EventCategory, e.EventType, e.Environment, e.SortOrder,
    p.Id AS PerformanceId, p.Id, p.DistanceInches, p.TimeSeconds,
    (SELECT pp.Percentile FROM PerformancePercentiles pp WHERE pp.PerformanceId = p.Id) AS Percentile,
    se.StartDate AS SeasonStartDate, se.Name AS SeasonName
FROM Athletes a
INNER JOIN PerformanceAthletes pa ON pa.AthleteId = a.Id
INNER JOIN Performances p ON p.Id = pa.PerformanceId AND p.AthleteId IS NULL AND p.ResultStatus IN (0, 5)
INNER JOIN Events e ON e.Id = p.EventId
INNER JOIN Meets m ON m.Id = p.MeetId
INNER JOIN Seasons se ON se.Id = m.SeasonId

ORDER BY a.LastName, a.FirstName;
";

        var results = await connection.QueryAsync<Athlete, Event, Performance, SeasonMarker, AthleteEventParticipation>(
            sql,
            (athlete, eventInfo, performance, season) => new AthleteEventParticipation
            {
                Athlete = athlete,
                Event = eventInfo,
                Performance = performance,
                SeasonStartDate = season.SeasonStartDate,
                SeasonName = season.SeasonName
            },
            splitOn: "EventId,PerformanceId,SeasonStartDate"
        );

        return results.ToList();
    }

    public async Task<int> CreateAsync(Athlete athlete)
    {
        using var connection = connectionFactory.CreateConnection();
        var sql = "INSERT INTO Athletes (FirstName, LastName, Gender, GraduationYear) OUTPUT INSERTED.Id VALUES (@FirstName, @LastName, @Gender, @GraduationYear)";
        return await connection.ExecuteScalarAsync<int>(sql, athlete);
    }

    public async Task<bool> UpdateAsync(Athlete athlete)
    {
        using var connection = connectionFactory.CreateConnection();
        var sql = "UPDATE Athletes SET FirstName = @FirstName, LastName = @LastName, Gender = @Gender, GraduationYear = @GraduationYear WHERE Id = @Id";
        var rowsAffected = await connection.ExecuteAsync(sql, athlete);
        return rowsAffected > 0;
    }

    public async Task<bool> DeleteAsync(Athlete athlete)
    {
        using var connection = connectionFactory.CreateConnection();
        var sql = "DELETE FROM Athletes WHERE Id = @Id";
        var rowsAffected = await connection.ExecuteAsync(sql, new { athlete.Id });
        return rowsAffected > 0;
    }

    public async Task<Athlete?> GetBySlugWithBasicInfoAsync(string slug)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = "SELECT * FROM Athletes";
        var athletes = await connection.QueryAsync<Athlete>(sql);
        
        var slugHelper = new SlugHelper();
        return athletes.FirstOrDefault(a => slugHelper.GenerateSlug($"{a.FirstName}-{a.LastName}") == slug);
    }

    public async Task<List<AthletePerformanceDto>> GetAllPerformancesForAthleteAsync(int athleteId)
    {
        using var connection = connectionFactory.CreateConnection();
        
        const string sql = """
                        SELECT * FROM (
                            -- Individual performances
                            SELECT
                                    p.Id as PerformanceId,
                                    e.Id as EventId,
                                    e.Name as EventName,
                                    e.EventKey,
                                    e.EventCategorySortOrder,
                                    e.SortOrder as EventSortOrder,
                                    e.EventType,
                                    e.Environment,
                                    p.TimeSeconds,
                                    p.DistanceInches,
                                    p.PersonalBest,
                                    p.PRAtTime,
                                    p.PreviousBest,
                                    p.SRAtTime,
                                    CAST(CASE WHEN p.SRAtTime = 1 AND EXISTS (SELECT 1
                                                                              FROM Performances q
                                                                              INNER JOIN Meets qm ON qm.Id = q.MeetId
                                                                              WHERE q.EventId = p.EventId AND q.ResultStatus = 0 AND qm.Date < m.Date)
                                         THEN 1 ELSE 0 END AS BIT) as BrokeRecord,
                                    p.SchoolRecord,
                                    p.SeasonBest,
                                    (SELECT MIN(lb.Rank)
                                    FROM Leaderboards lb
                                    WHERE lb.PerformanceId = p.Id) as AllTimeRank,
                                    (SELECT pp.Percentile
                                    FROM PerformancePercentiles pp
                                    WHERE pp.PerformanceId = p.Id) as Percentile,
                                    es.EventMarkCount,
                                    es.MedianValue,
                                    es.Q1Value,
                                    es.Q3Value,
                                    m.Date as MeetDate,
                                    m.Name as MeetName,
                                    s.Name as SeasonName,
                                    s.StartDate as SeasonStartDate,
                                    NULL as RelayAthletes
                            FROM
                                    Performances p
                                    INNER JOIN Events e ON e.Id = p.EventId
                                    INNER JOIN Meets m ON m.Id = p.MeetId
                                    INNER JOIN Seasons s ON s.Id = m.SeasonId
                                    LEFT JOIN EventStatistics es ON es.EventId = e.Id
                            WHERE
                                    p.AthleteId = @AthleteId
                                    AND p.ResultStatus = 0

                            UNION ALL

                            -- Relay performances where this athlete was a team member
                            SELECT
                                    p.Id as PerformanceId,
                                    e.Id as EventId,
                                    e.Name as EventName,
                                    e.EventKey,
                                    e.EventCategorySortOrder,
                                    e.SortOrder as EventSortOrder,
                                    e.EventType,
                                    e.Environment,
                                    p.TimeSeconds,
                                    p.DistanceInches,
                                    p.PersonalBest,
                                    p.PRAtTime,
                                    p.PreviousBest,
                                    p.SRAtTime,
                                    CAST(CASE WHEN p.SRAtTime = 1 AND EXISTS (SELECT 1
                                                                              FROM Performances q
                                                                              INNER JOIN Meets qm ON qm.Id = q.MeetId
                                                                              WHERE q.EventId = p.EventId AND q.ResultStatus = 0 AND qm.Date < m.Date)
                                         THEN 1 ELSE 0 END AS BIT) as BrokeRecord,
                                    p.SchoolRecord,
                                    p.SeasonBest,
                                    (SELECT MIN(lb.Rank)
                                    FROM Leaderboards lb
                                    WHERE lb.PerformanceId = p.Id) as AllTimeRank,
                                    (SELECT pp.Percentile
                                    FROM PerformancePercentiles pp
                                    WHERE pp.PerformanceId = p.Id) as Percentile,
                                    es.EventMarkCount,
                                    es.MedianValue,
                                    es.Q1Value,
                                    es.Q3Value,
                                    m.Date as MeetDate,
                                    m.Name as MeetName,
                                    s.Name as SeasonName,
                                    s.StartDate as SeasonStartDate,
                                    (SELECT STRING_AGG(a2.FirstName + ' ' + a2.LastName, '|~|')
                                     FROM PerformanceAthletes pa2
                                     INNER JOIN Athletes a2 ON a2.Id = pa2.AthleteId
                                     WHERE pa2.PerformanceId = p.Id) as RelayAthletes
                            FROM
                                    Performances p
                                    INNER JOIN PerformanceAthletes pa ON pa.PerformanceId = p.Id
                                    INNER JOIN Events e ON e.Id = p.EventId
                                    INNER JOIN Meets m ON m.Id = p.MeetId
                                    INNER JOIN Seasons s ON s.Id = m.SeasonId
                                    LEFT JOIN EventStatistics es ON es.EventId = e.Id
                            WHERE
                                    pa.AthleteId = @AthleteId
                                    AND p.AthleteId IS NULL
                                    AND p.ResultStatus = 0
                        ) AS combined
                        ORDER BY
                                SeasonStartDate DESC,
                                EventCategorySortOrder,
                                MeetDate DESC
                        """;
        
        var performances = await connection.QueryAsync<AthletePerformanceDto>(sql, new { AthleteId = athleteId });
        return performances.ToList();
    }

    public async Task<List<AthletePerformanceDto>> GetNoMarkResultsForAthleteAsync(int athleteId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                        SELECT
                                p.Id as PerformanceId,
                                e.Id as EventId,
                                e.Name as EventName,
                                e.EventKey,
                                e.EventCategorySortOrder,
                                e.SortOrder as EventSortOrder,
                                e.EventType,
                                e.Environment,
                                p.ResultStatus,
                                CASE WHEN p.ResultStatus = 5 THEN (SELECT MIN(mp.Place) FROM MeetPlacings mp WHERE mp.PerformanceId = p.Id) END as Place,
                                m.Date as MeetDate,
                                m.Name as MeetName,
                                s.Name as SeasonName,
                                s.StartDate as SeasonStartDate,
                                CASE WHEN p.AthleteId IS NULL THEN
                                    (SELECT STRING_AGG(a2.FirstName + ' ' + a2.LastName, '|~|')
                                     FROM PerformanceAthletes pa2
                                     INNER JOIN Athletes a2 ON a2.Id = pa2.AthleteId
                                     WHERE pa2.PerformanceId = p.Id)
                                END as RelayAthletes
                        FROM
                                Performances p
                                INNER JOIN Events e ON e.Id = p.EventId
                                INNER JOIN Meets m ON m.Id = p.MeetId
                                INNER JOIN Seasons s ON s.Id = m.SeasonId
                        WHERE
                                p.ResultStatus <> 0
                                AND (p.AthleteId = @AthleteId
                                     OR (p.AthleteId IS NULL AND EXISTS (SELECT 1 FROM PerformanceAthletes pa WHERE pa.PerformanceId = p.Id AND pa.AthleteId = @AthleteId)))
                        ORDER BY m.Date DESC
                        """;

        var results = await connection.QueryAsync<AthletePerformanceDto>(sql, new { AthleteId = athleteId });
        return results.ToList();
    }

    public async Task<List<EventRecordDto>> GetSchoolRecordsForEventsAsync(IEnumerable<int> eventIds)
    {
        var ids = eventIds.Distinct().ToList();
        if (ids.Count == 0) return new List<EventRecordDto>();

        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                        SELECT
                                e.Id as EventId,
                                p.TimeSeconds,
                                p.DistanceInches
                        FROM Leaderboards lb
                        INNER JOIN Performances p ON p.Id = lb.PerformanceId
                        INNER JOIN Events e ON e.Id = p.EventId
                        WHERE lb.Rank = 1
                          AND e.Id IN @EventIds
                        """;

        var records = await connection.QueryAsync<EventRecordDto>(sql, new { EventIds = ids });
        return records.ToList();
    }
}