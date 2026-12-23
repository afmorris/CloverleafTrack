using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.DataAccess.Interfaces;
using Dapper;

namespace CloverleafTrack.DataAccess.Repositories;

public class HomeRepository(IDbConnectionFactory connectionFactory) : IHomeRepository
{
    public async Task<List<LatestMeetDto>> GetLatestMeetsAsync(DateTime today)
    {
        using var connection = connectionFactory.CreateConnection();
        // EntryStatus 3 is "complete": a meet that is still being typed in would headline with half its results.
        const string sql = """
                           SELECT TOP 5
                               m.Id,
                               m.Name,
                               m.Date,
                               s.Name AS SeasonName,
                               (SELECT COUNT(*)
                                FROM (
                                    SELECT p.AthleteId
                                    FROM Performances p
                                    INNER JOIN Meets sm ON sm.Id = p.MeetId
                                    WHERE sm.SeasonId = m.SeasonId AND p.AthleteId IS NOT NULL
                                    UNION
                                    SELECT pa.AthleteId
                                    FROM Performances p
                                    INNER JOIN Meets sm ON sm.Id = p.MeetId
                                    INNER JOIN PerformanceAthletes pa ON pa.PerformanceId = p.Id
                                    WHERE sm.SeasonId = m.SeasonId
                                ) athletes) AS SeasonAthletes,
                               CAST(CASE WHEN EXISTS (SELECT 1 FROM Performances p WHERE p.MeetId = m.Id AND p.SRAtTime = 1) THEN 1 ELSE 0 END AS bit) AS HasRecord,
                               CAST(CASE WHEN EXISTS (SELECT 1 FROM Performances p INNER JOIN Leaderboards lb ON lb.PerformanceId = p.Id WHERE p.MeetId = m.Id AND lb.Rank <= 10) THEN 1 ELSE 0 END AS bit) AS HasTopTen,
                               CAST(CASE WHEN EXISTS (SELECT 1 FROM Performances p WHERE p.MeetId = m.Id AND p.PersonalBest = 1) THEN 1 ELSE 0 END AS bit) AS HasPersonalRecord
                           FROM Meets m
                           INNER JOIN Seasons s ON s.Id = m.SeasonId
                           WHERE m.EntryStatus = 3
                             AND m.Date < DATEADD(day, 1, @Today)
                             AND EXISTS (SELECT 1 FROM Performances p WHERE p.MeetId = m.Id)
                           ORDER BY m.Date DESC, m.Id DESC
                           """;
        return (await connection.QueryAsync<LatestMeetDto>(sql, new { Today = today.Date })).ToList();
    }

    public async Task<List<RecordBreakDto>> GetRecordBreaksAsync(string seasonName)
    {
        using var connection = connectionFactory.CreateConnection();
        const string sql = """
                           SELECT
                               m.Id AS MeetId,
                               m.Name AS MeetName,
                               m.Date AS MeetDate,
                               e.Id AS EventId,
                               e.Name AS EventName,
                               e.EventKey,
                               e.EventType,
                               e.EventCategory,
                               e.Environment,
                               e.Gender,
                               p.TimeSeconds,
                               p.DistanceInches,
                               a.FirstName + ' ' + a.LastName AS AthleteName,
                               (SELECT STRING_AGG(ra.FirstName + ' ' + ra.LastName, '|~|') WITHIN GROUP (ORDER BY pa.Id)
                                FROM PerformanceAthletes pa
                                INNER JOIN Athletes ra ON ra.Id = pa.AthleteId
                                WHERE pa.PerformanceId = p.Id) AS RelayNames,
                               (SELECT MAX(pl.Place)
                                FROM MeetPlacings pl
                                WHERE pl.PerformanceId = p.Id
                                HAVING COUNT(*) = 1 AND MAX(pl.MeetParticipantId) IS NULL) AS Place,
                               old.TimeSeconds AS OldTimeSeconds,
                               old.DistanceInches AS OldDistanceInches,
                               old.Date AS OldDate
                           FROM Performances p
                           INNER JOIN Meets m ON m.Id = p.MeetId
                           INNER JOIN Seasons s ON s.Id = m.SeasonId
                           INNER JOIN Events e ON e.Id = p.EventId
                           LEFT JOIN Athletes a ON a.Id = p.AthleteId
                           OUTER APPLY (
                               SELECT TOP 1 q.TimeSeconds, q.DistanceInches, qm.Date
                               FROM Performances q
                               INNER JOIN Meets qm ON qm.Id = q.MeetId
                               WHERE q.EventId = p.EventId AND q.ResultStatus = 0 AND qm.Date < m.Date
                               ORDER BY COALESCE(q.TimeSeconds, -q.DistanceInches), qm.Date
                           ) old
                           WHERE s.Name = @SeasonName AND p.SRAtTime = 1
                           ORDER BY m.Date, p.Id
                           """;
        return (await connection.QueryAsync<RecordBreakDto>(sql, new { SeasonName = seasonName })).ToList();
    }

    public async Task<List<ReturningMarkDto>> GetReturningTopTenAsync(int graduatingYear)
    {
        using var connection = connectionFactory.CreateConnection();
        const string sql = """
                           SELECT
                               e.Name AS EventName,
                               e.EventKey,
                               e.EventType,
                               e.Environment,
                               e.Gender,
                               p.TimeSeconds,
                               p.DistanceInches,
                               lb.Rank,
                               (SELECT COUNT(*) FROM Performances q WHERE q.EventId = e.Id AND q.ResultStatus = 0) AS EventMarks,
                               (SELECT COUNT(DISTINCT q.AthleteId) FROM Performances q WHERE q.EventId = e.Id AND q.ResultStatus = 0) AS EventAthletes,
                               a.FirstName + ' ' + a.LastName AS AthleteName,
                               a.GraduationYear,
                               (SELECT STRING_AGG(ra.FirstName + ' ' + ra.LastName, '|~|') WITHIN GROUP (ORDER BY pa.Id)
                                FROM PerformanceAthletes pa
                                INNER JOIN Athletes ra ON ra.Id = pa.AthleteId
                                WHERE pa.PerformanceId = p.Id) AS RelayNames
                           FROM Leaderboards lb
                           INNER JOIN Performances p ON p.Id = lb.PerformanceId
                           INNER JOIN Events e ON e.Id = p.EventId
                           LEFT JOIN Athletes a ON a.Id = p.AthleteId
                           WHERE lb.Rank <= 10
                             AND (
                                 (a.IsActive = 1 AND a.GraduationYear >= @GraduatingYear)
                                 OR (p.AthleteId IS NULL
                                     AND EXISTS (SELECT 1 FROM PerformanceAthletes pa WHERE pa.PerformanceId = p.Id)
                                     AND NOT EXISTS (
                                         SELECT 1
                                         FROM PerformanceAthletes pa
                                         INNER JOIN Athletes ra ON ra.Id = pa.AthleteId
                                         WHERE pa.PerformanceId = p.Id AND (ra.IsActive = 0 OR ra.GraduationYear < @GraduatingYear)))
                             )
                           """;
        return (await connection.QueryAsync<ReturningMarkDto>(sql, new { GraduatingYear = graduatingYear })).ToList();
    }
}
