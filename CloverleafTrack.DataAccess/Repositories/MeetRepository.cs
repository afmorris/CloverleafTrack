using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.DataAccess.Interfaces;
using CloverleafTrack.Models;
using Dapper;
using Slugify;

namespace CloverleafTrack.DataAccess.Repositories;

public class MeetRepository(IDbConnectionFactory connectionFactory) : IMeetRepository
{
    public async Task<List<Meet>> GetMeetsForSeasonAsync(int seasonId)
    {
        using  var connection = connectionFactory.CreateConnection();
        // Counts are subqueries, not COUNT + GROUP BY: m.* with a hand-written GROUP BY list broke every time a column was added to Meets
        // (MeetLevel, OfficialResultsUrl), which made every /seasons/{name} page return a 500 (BRAIN.md [C125]).
        const string sql = """
                           SELECT
                                m.*,
                                (SELECT COUNT(*) FROM Performances p WHERE p.MeetId = m.Id AND p.PRAtTime = 1) AS PRCount,
                                (SELECT COUNT(*) FROM Performances p2 WHERE p2.MeetId = m.Id AND p2.SRAtTime = 1) AS SchoolRecordCount,
                                l.*
                           FROM
                                Meets m
                                INNER JOIN Locations l ON m.LocationId = l.Id
                           WHERE
                                m.SeasonId = @SeasonId
                           ORDER BY
                                m.Date
                           """;

        var result = await connection.QueryAsync<Meet, Location, Meet>(
            sql,
            (meet, location) =>
            {
                meet.Location = location;
                return meet;
            },
            new { SeasonId = seasonId },
            splitOn: "Id,Id");
        
        return result.ToList();
    }

    public async Task<Meet?> GetMeetBasicInfoBySlugAsync(string slug)
     {
          using var connection = connectionFactory.CreateConnection();
          
          const string sql = """
                              SELECT
                                   m.*,
                                   l.*,
                                   s.*
                              FROM
                                   Meets m
                                   INNER JOIN Locations l ON m.LocationId = l.Id
                                   INNER JOIN Seasons s ON s.Id = m.SeasonId
                              """;
          
          var meets = await connection.QueryAsync<Meet, Location, Season, Meet>(
               sql,
               (meet, location, season) =>
               {
                    meet.Location = location;
                    meet.Season = season;
                    return meet;
               },
               splitOn: "Id,Id");
          
          // Filter by slug
          var slugHelper = new SlugHelper();
          return meets.FirstOrDefault(m => slugHelper.GenerateSlug(m.Name) == slug);
     }

     public async Task<List<MeetPerformanceDto>> GetPerformancesForMeetAsync(int meetId)
     {
          using var connection = connectionFactory.CreateConnection();
          
          const string sql = """
                              SELECT
                                   p.Id as PerformanceId,
                                   e.Id as EventId,
                                   e.Name as EventName,
                                   e.EventKey as EventKey,
                                   e.SortOrder as EventSortOrder,
                                   e.EventCategory,
                                   e.Gender as EventGender,
                                   e.EventType,
                                   a.Id as AthleteId,
                                   CASE 
                                        WHEN p.AthleteId IS NULL THEN 
                                             -- For relays, concatenate all athlete names
                                             (SELECT STRING_AGG(a2.FirstName + ' ' + a2.LastName, '|~|')
                                             FROM PerformanceAthletes pa
                                             INNER JOIN Athletes a2 ON a2.Id = pa.AthleteId
                                             WHERE pa.PerformanceId = p.Id)
                                        ELSE 
                                             a.FirstName + ' ' + a.LastName
                                   END as AthleteName,
                                   p.TimeSeconds,
                                   p.DistanceInches,
                                   p.PersonalBest,
                                   p.PRAtTime,
                                   p.PreviousBest,
                                   p.SRAtTime,
                                   p.SchoolRecord,
                                   p.SeasonBest,
                                   p.ResultStatus,
                                   (
                                    SELECT MIN(lb.Rank) 
                                    FROM Leaderboards lb 
                                    WHERE lb.PerformanceId = p.Id
                                   ) as AllTimeRank,
                                   e.EventCategorySortOrder
                              FROM
                                   Performances p
                                   INNER JOIN Events e ON e.Id = p.EventId
                                   LEFT JOIN Athletes a ON a.Id = p.AthleteId
                              WHERE
                                   p.MeetId = @MeetId
                              ORDER BY
                                   e.Gender,
                                   e.EventCategorySortOrder,
                                   e.SortOrder,
                                   CASE WHEN p.TimeSeconds IS NOT NULL THEN p.TimeSeconds ELSE 999999 END ASC,
                                   p.DistanceInches DESC
                              """;
          
          var performances = await connection.QueryAsync<MeetPerformanceDto>(sql, new { MeetId = meetId });
          return performances.ToList();
     }

     public async Task<List<Meet>> GetAllMeetsWithStatsAsync()
     {
          using var connection = connectionFactory.CreateConnection();
          
          const string sql = """
                              SELECT
                                   m.Id,
                                   m.Name,
                                   m.Date,
                                   m.Environment,
                                   m.HandTimed,
                                   m.LocationId,
                                   m.SeasonId,
                                   m.EntryStatus,
                                   m.MeetType,
                                   COUNT(p.Id) AS PerformanceCount,
                                   COUNT(CASE WHEN p.PRAtTime = 1 THEN 1 END) AS PRCount,
                                   (SELECT COUNT(*) FROM Performances p2 WHERE p2.MeetId = m.Id AND p2.SRAtTime = 1) AS SchoolRecordCount,
                                   l.Id,
                                   l.Name,
                                   l.City,
                                   l.State,
                                   l.ZipCode,
                                   l.Country,
                                   s.Id,
                                   s.Name,
                                   s.StartDate,
                                   s.EndDate
                              FROM
                                   Meets m
                                   INNER JOIN Locations l ON m.LocationId = l.Id
                                   INNER JOIN Seasons s ON s.Id = m.SeasonId
                                   LEFT JOIN Performances p ON p.MeetId = m.Id
                              GROUP BY
                                   m.Id,
                                   m.Name,
                                   m.Date,
                                   m.Environment,
                                   m.HandTimed,
                                   m.LocationId,
                                   m.SeasonId,
                                   m.EntryStatus,
                                   m.MeetType,
                                   m.ScoringTemplateId,
                                   l.Id,
                                   l.Name,
                                   l.City,
                                   l.State,
                                   l.ZipCode,
                                   l.Country,
                                   s.Id,
                                   s.Name,
                                   s.StartDate,
                                   s.EndDate
                              ORDER BY
                                   s.StartDate DESC,
                                   m.Date DESC
                              """;
          
          var meets = await connection.QueryAsync<Meet, Location, Season, Meet>(
               sql,
               (meet, location, season) =>
               {
                    meet.Location = location;
                    meet.Season = season;
                    return meet;
               },
               splitOn: "Id,Id");
          
          return meets.ToList();
     }

     public async Task<Dictionary<int, int>> GetRecordEventCountsBySeasonAsync()
     {
          using var connection = connectionFactory.CreateConnection();
          const string sql = """
                              SELECT m.SeasonId, COUNT(DISTINCT p.EventId) AS Events
                              FROM Performances p
                              INNER JOIN Meets m ON m.Id = p.MeetId
                              WHERE p.SRAtTime = 1
                              GROUP BY m.SeasonId
                              """;
          var counts = await connection.QueryAsync<(int SeasonId, int Events)>(sql);
          return counts.ToDictionary(c => c.SeasonId, c => c.Events);
     }

     public async Task<int> GetUniqueAthleteCountForMeetAsync(int meetId)
     {
          using var connection = connectionFactory.CreateConnection();
          
          const string sql = """
                              WITH AllAthletes AS (
                                   -- Individual performances
                                   SELECT DISTINCT a.Id as AthleteId
                                   FROM Performances p
                                   INNER JOIN Athletes a ON a.Id = p.AthleteId
                                   WHERE p.MeetId = @MeetId AND p.AthleteId IS NOT NULL
                                   
                                   UNION
                                   
                                   -- Relay performances
                                   SELECT DISTINCT pa.AthleteId
                                   FROM Performances p
                                   INNER JOIN PerformanceAthletes pa ON pa.PerformanceId = p.Id
                                   WHERE p.MeetId = @MeetId
                              )
                              SELECT COUNT(*) FROM AllAthletes
                              """;
          
          return await connection.ExecuteScalarAsync<int>(sql, new { MeetId = meetId });
     }

     public async Task<Dictionary<int, int>> GetRelayRanksForMeetAsync(int meetId)
     {
          using var connection = connectionFactory.CreateConnection();

          // A lineup is its set of athletes: SortedAthleteHash is missing on some rows. Equal marks share a place, and only a
          // lineup's best counts, as on the event page. With fewer than ten lineups "top 10" would mean nothing.
          const string sql = """
                              WITH Relays AS (
                                   SELECT
                                        p.Id,
                                        p.MeetId,
                                        p.EventId,
                                        CASE WHEN p.DistanceInches IS NOT NULL THEN -p.DistanceInches ELSE p.TimeSeconds END AS Value,
                                        COALESCE(
                                             (SELECT STRING_AGG(CAST(pa.AthleteId AS VARCHAR(12)), ',') WITHIN GROUP (ORDER BY pa.AthleteId)
                                              FROM PerformanceAthletes pa
                                              WHERE pa.PerformanceId = p.Id),
                                             CONCAT('performance ', p.Id)) AS Lineup
                                   FROM
                                        Performances p
                                   WHERE
                                        p.AthleteId IS NULL
                                        AND p.ResultStatus = 0
                                        AND p.EventId IN (SELECT EventId FROM Performances WHERE MeetId = @MeetId AND AthleteId IS NULL)
                              ),
                              Bests AS (
                                   SELECT EventId, Lineup, MIN(Value) AS Value
                                   FROM Relays
                                   GROUP BY EventId, Lineup
                              ),
                              Ranked AS (
                                   SELECT
                                        EventId, Lineup, Value,
                                        RANK() OVER (PARTITION BY EventId ORDER BY Value) AS Place,
                                        COUNT(*) OVER (PARTITION BY EventId) AS Lineups
                                   FROM Bests
                              )
                              SELECT r.Id AS PerformanceId, k.Place
                              FROM Relays r
                              INNER JOIN Ranked k ON k.EventId = r.EventId AND k.Lineup = r.Lineup AND k.Value = r.Value
                              WHERE r.MeetId = @MeetId AND k.Place <= 10 AND k.Lineups >= 10
                              """;

          var ranks = await connection.QueryAsync<(int PerformanceId, long Place)>(sql, new { MeetId = meetId });
          return ranks.ToDictionary(r => r.PerformanceId, r => (int)r.Place);
     }

     public async Task<List<MeetParticipant>> GetParticipantsForMeetAsync(int meetId)
     {
          using var connection = connectionFactory.CreateConnection();
          const string sql = """
                              SELECT mp.*, s.*
                              FROM MeetParticipants mp
                              INNER JOIN Schools s ON s.Id = mp.SchoolId AND s.Deleted = 0
                              WHERE mp.MeetId = @MeetId AND mp.Deleted = 0
                              ORDER BY mp.SortOrder, s.Name
                              """;

          var results = await connection.QueryAsync<MeetParticipant, School, MeetParticipant>(
               sql,
               (participant, school) => { participant.School = school; return participant; },
               new { MeetId = meetId },
               splitOn: "Id");

          return results.ToList();
     }

     public async Task<List<MeetTeamResult>> GetTeamResultsForMeetsAsync(List<int> meetIds)
     {
          if (meetIds.Count == 0) return new List<MeetTeamResult>();
          using var connection = connectionFactory.CreateConnection();
          const string sql = """
                              SELECT mtr.*, mp.*, s.*
                              FROM MeetTeamResults mtr
                              LEFT JOIN MeetParticipants mp ON mp.Id = mtr.OpponentMeetParticipantId AND mp.Deleted = 0
                              LEFT JOIN Schools s ON s.Id = mp.SchoolId AND s.Deleted = 0
                              WHERE mtr.MeetId IN @MeetIds AND mtr.Deleted = 0
                              ORDER BY mtr.MeetId, mtr.Gender, mtr.Id
                              """;

          var results = await connection.QueryAsync<MeetTeamResult, MeetParticipant, School, MeetTeamResult>(
               sql,
               (result, participant, school) =>
               {
                    if (participant != null)
                    {
                         participant.School = school ?? new School();
                         result.OpponentMeetParticipant = participant;
                    }
                    return result;
               },
               new { MeetIds = meetIds },
               splitOn: "Id,Id");

          return results.ToList();
     }

    public async Task<List<MeetScoreMark>> GetMeetScoreMarksAsync()
    {
        using var connection = connectionFactory.CreateConnection();
        const string sql = """
                           SELECT
                                p.Id AS PerformanceId,
                                p.MeetId,
                                m.Date AS MeetDate,
                                m.MeetLevel,
                                s.StartDate AS SeasonStartDate,
                                p.EventId,
                                p.AthleteId,
                                CAST(CASE WHEN e.EventType IN (0, 2, 4, 5) THEN 1 ELSE 0 END AS BIT) AS IsFieldEvent,
                                CASE WHEN e.EventType IN (0, 2, 4, 5) THEN p.DistanceInches ELSE p.TimeSeconds END AS Value,
                                pp.Percentile,
                                COALESCE(es.EventMarkCount, 0) AS EventMarkCount
                           FROM
                                Performances p
                                INNER JOIN Meets m ON m.Id = p.MeetId
                                INNER JOIN Seasons s ON s.Id = m.SeasonId
                                INNER JOIN Events e ON e.Id = p.EventId
                                LEFT JOIN PerformancePercentiles pp ON pp.PerformanceId = p.Id
                                LEFT JOIN EventStatistics es ON es.EventId = p.EventId
                           WHERE p.ResultStatus = 0
                           """;

        var marks = await connection.QueryAsync<MeetScoreMark>(sql);
        return marks.ToList();
    }
}