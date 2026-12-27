-- December 2026 audit, part B: the data errors that the saved result files or the rows themselves confirm (B1, B3, B4, B7, B9, B11).
-- Run part 1 alone first. It only reads, and lists the 13 rows that part 2 changes. Rows are found by meet, event and exact mark, never by Id.
-- Idempotent: a second run finds nothing. Part 2 stops without changing anything if it finds more than 13 rows.
--
-- Old values, by item:
--   B1  2018 Oberlin GP #3, 4x800M 9:22.38 (562.38; Vaughan, West, Max Gucker, Gynn): was girls indoor, becomes boys indoor.
--       The girls record is then the best girls time on file (10:16.69; Munchick, Porras, Spencer, Stoner). The 2018 girls team's 11:57.62 was the
--       record from that day until it was beaten.
--   B3  2010 Kimberly Relays, Adrian Medina girls 800M 2:19.20 (139.2), no place: deleted. His boys 800M 2:19.02, 12th, stays (that is the published result).
--   B4  2025 Nikki Reynolds, boys 4x200M 1:53.79 (113.79; Myers, Smith, Kilgore, Kovach): deleted. It is the girls time; the boys ran 1:38.48, which stays.
--       2025 Ravenna-Streetsboro, boys 4x100M 52.13 (Neill, Jordan, Pamer, Davis): deleted. It is the girls time; the boys ran 48.56, which stays.
--   B7  Vince Beebe (class of 2000) 400M 49.93: was at the 2010 State meet (2010-06-04), moves to the 2000 State meet (2000-06-03).
--       Confirmed: 11th in the preliminaries on 2000-06-02 (oh.milesplit.com/meets/191285/results/344597/raw). He is not in OHSAA's 2010 results.
--       He ran 49.66 at the 2000 Regional a week earlier. No result sheet for either State meet is saved here, so check this one.
--   B9  Brooklynn Crist, standing copies of seated results, deleted; the seated rows stay:
--       2019 Cowen Redbird 100M 21.18, 400M 1:20.52 (80.52), 800M 2:56.71 (176.71), shot put 15-00.00 (180); 2019 PTC shot put 13-01.00 (157).
--       Bridgette Donahue, 2019 Ravenna-Streetsboro 100M 1:05.40 (65.4; places 1 and 1) and shot put 7-00.00 (84; places 16 and 18): moved to the
--       seated events. Their places are deleted, because seated events don't score.
--   B11 1996 Medina County 4x800M 10:37.20 (637.2) is on file twice, both 4th. The row that lists Ann Massi twice is deleted;
--       the one with Ann and Stephanie Massi stays.
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
DROP TABLE IF EXISTS #Rows, #Fix;
SELECT p.Id, p.AthleteId, p.EventId, p.MeetId, m.Name AS Meet, CAST(m.[Date] AS date) AS MeetDate, e.Name AS EventName, e.Gender, e.Environment,
       ROUND(COALESCE(p.TimeSeconds, p.DistanceInches), 2) AS Mark, a.FirstName + N' ' + a.LastName AS Athlete, a.GraduationYear
INTO #Rows
FROM Performances p
INNER JOIN Meets m ON m.Id = p.MeetId
INNER JOIN Events e ON e.Id = p.EventId
LEFT JOIN Athletes a ON a.Id = p.AthleteId
WHERE p.ResultStatus = 0;

SELECT * INTO #Fix FROM (
    SELECT 'B1' AS Item, r.Id, 'move to event' AS Change, e.Id AS NewEventId, CAST(NULL AS INT) AS NewMeetId
    FROM #Rows r INNER JOIN Events e ON e.EventKey = 'BOYS_INDOOR_4X800M_RELAY'
    WHERE r.Meet = N'2018 Oberlin College Grand Prix Series #3' AND r.MeetDate = '2018-02-03' AND r.EventName LIKE '4x800M%' AND r.Gender = 2 AND r.Mark = 562.38
    UNION ALL
    SELECT 'B3', r.Id, 'delete', NULL, NULL
    FROM #Rows r
    WHERE r.Meet = N'2010 Kimberly Relays' AND r.Athlete = N'Adrian Medina' AND r.EventName = '800M' AND r.Gender = 2 AND r.Mark = 139.2
      AND EXISTS (SELECT 1 FROM #Rows k WHERE k.MeetId = r.MeetId AND k.AthleteId = r.AthleteId AND k.EventName = '800M' AND k.Gender = 1 AND k.Mark = 139.02)
    UNION ALL
    SELECT 'B4', r.Id, 'delete', NULL, NULL
    FROM #Rows r
    INNER JOIN (VALUES (N'2025 Nikki Reynolds Invitational', '4x200M%', 113.79, 98.48), (N'2025 Ravenna-Streetsboro Double Dual', '4x100M%', 52.13, 48.56)) x (Meet, EventName, Wrong, Kept)
        ON r.Meet = x.Meet AND r.EventName LIKE x.EventName AND r.Mark = x.Wrong
    WHERE r.Gender = 1 AND r.AthleteId IS NULL
      AND EXISTS (SELECT 1 FROM #Rows k WHERE k.MeetId = r.MeetId AND k.EventId = r.EventId AND k.Mark = x.Kept)
      AND EXISTS (SELECT 1 FROM #Rows g WHERE g.MeetId = r.MeetId AND g.Gender = 2 AND g.EventName = r.EventName AND g.Mark = r.Mark)
    UNION ALL
    SELECT 'B7', r.Id, 'move to meet', NULL, m.Id
    FROM #Rows r INNER JOIN Meets m ON m.Name = N'2000 OHSAA Division I State Track and Field Championships' AND CAST(m.[Date] AS date) = '2000-06-03'
    WHERE r.Meet = N'2010 OHSAA Division I State Track and Field Championships' AND r.Athlete = N'Vince Beebe' AND r.EventName = '400M' AND r.Mark = 49.93
      AND NOT EXISTS (SELECT 1 FROM #Rows k WHERE k.MeetId = m.Id AND k.AthleteId = r.AthleteId AND k.EventId = r.EventId)
    UNION ALL
    SELECT 'B9', r.Id, 'delete', NULL, NULL
    FROM #Rows r
    WHERE r.Meet IN (N'2019 Cowen Redbird Invitational', N'2019 PTC Track Championships') AND r.Athlete = N'Brooklynn Crist' AND r.EventName NOT LIKE 'Seated%'
      AND EXISTS (SELECT 1 FROM #Rows k WHERE k.MeetId = r.MeetId AND k.AthleteId = r.AthleteId AND k.EventName = 'Seated ' + r.EventName AND k.Mark = r.Mark)
    UNION ALL
    SELECT 'B9', r.Id, 'move to event', e.Id, NULL
    FROM #Rows r INNER JOIN Events e ON e.Name = 'Seated ' + r.EventName AND e.Gender = 2 AND e.Environment = 1
    WHERE r.Meet = N'2019 Ravenna-Streetsboro Double Dual' AND r.Athlete = N'Bridgette Donahue'
      AND (r.EventName = '100M' AND r.Mark = 65.4 OR r.EventName = 'Shot Put' AND r.Mark = 84)
    UNION ALL
    SELECT 'B11', r.Id, 'delete', NULL, NULL
    FROM #Rows r
    WHERE r.Meet = N'1996 Medina County Championships' AND r.EventName LIKE '4x800M%' AND r.Gender = 2 AND r.Mark = 637.2
      AND (SELECT COUNT(*) FROM PerformanceAthletes pa WHERE pa.PerformanceId = r.Id) > (SELECT COUNT(DISTINCT pa.AthleteId) FROM PerformanceAthletes pa WHERE pa.PerformanceId = r.Id)
      AND EXISTS (SELECT 1 FROM #Rows k WHERE k.MeetId = r.MeetId AND k.EventId = r.EventId AND k.Mark = r.Mark AND k.Id <> r.Id)
) f;
GO
-- Part 1. Preview (read-only): expect 13 rows, or none once this has been run.
SELECT f.Item, f.Change, r.Id AS PerformanceId, r.Meet, r.MeetDate, r.EventName, r.Gender, r.Mark, r.Athlete,
       (SELECT STRING_AGG(a.FirstName + ' ' + a.LastName, ' / ') FROM PerformanceAthletes pa INNER JOIN Athletes a ON a.Id = pa.AthleteId WHERE pa.PerformanceId = r.Id) AS RelayTeam,
       (SELECT STRING_AGG(CAST(mp.Place AS VARCHAR(9)), ', ') FROM MeetPlacings mp WHERE mp.PerformanceId = r.Id) AS Places,
       e.EventKey AS NewEvent, m.Name AS NewMeet
FROM #Fix f
INNER JOIN #Rows r ON r.Id = f.Id
LEFT JOIN Events e ON e.Id = f.NewEventId
LEFT JOIN Meets m ON m.Id = f.NewMeetId
ORDER BY LEN(f.Item), f.Item, f.Change, r.MeetDate, r.EventName;
GO
-- Part 2. Apply.
IF (SELECT COUNT(*) FROM #Fix) > 13 THROW 50090, 'More than 13 rows found: nothing was changed', 1;
IF NOT EXISTS (SELECT 1 FROM #Fix)
    PRINT 'Nothing left to fix';
ELSE
BEGIN
    BEGIN TRANSACTION;
    UPDATE p SET EventId = COALESCE(f.NewEventId, p.EventId), MeetId = COALESCE(f.NewMeetId, p.MeetId)
    FROM Performances p INNER JOIN #Fix f ON f.Id = p.Id WHERE f.Change <> 'delete';
    UPDATE me SET EventId = COALESCE(f.NewEventId, me.EventId), MeetId = COALESCE(f.NewMeetId, me.MeetId)
    FROM MeetEntries me INNER JOIN #Fix f ON f.Id = me.PerformanceId WHERE f.Change <> 'delete';
    UPDATE mp SET MeetId = f.NewMeetId FROM MeetPlacings mp INNER JOIN #Fix f ON f.Id = mp.PerformanceId WHERE f.NewMeetId IS NOT NULL;
    DELETE mp FROM MeetPlacings mp INNER JOIN #Fix f ON f.Id = mp.PerformanceId WHERE f.Change = 'delete' OR f.Item = 'B9';
    DELETE mea FROM MeetEntryAthletes mea INNER JOIN MeetEntries me ON me.Id = mea.MeetEntryId INNER JOIN #Fix f ON f.Id = me.PerformanceId WHERE f.Change = 'delete';
    DELETE me FROM MeetEntries me INNER JOIN #Fix f ON f.Id = me.PerformanceId WHERE f.Change = 'delete';
    DELETE pa FROM PerformanceAthletes pa INNER JOIN #Fix f ON f.Id = pa.PerformanceId WHERE f.Change = 'delete';
    DELETE h FROM PersonalBestHistory h INNER JOIN #Fix f ON f.Id = h.PerformanceId WHERE f.Change = 'delete';
    DELETE l FROM Leaderboards l INNER JOIN #Fix f ON f.Id = l.PerformanceId;
    DELETE pp FROM PerformancePercentiles pp INNER JOIN #Fix f ON f.Id = pp.PerformanceId;
    DELETE p FROM Performances p INNER JOIN #Fix f ON f.Id = p.Id WHERE f.Change = 'delete';
    COMMIT TRANSACTION;
    EXEC sp_RebuildRecordHistory;
    EXEC sp_RebuildLeaderboards;
END
GO
