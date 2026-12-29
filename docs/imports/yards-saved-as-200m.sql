-- Bill Heffelfinger's two state 220 yard results were saved as 200M, because the site had no races in yards. This moves them.
--   1960 Class A State Championships, 22.4, first. The Medina County Gazette of May 25, 1961 calls Heffelfinger the 1960 Class A 220 yard champion.
--   1962 Class AA State Championships, 21.6, second. The Gazette of May 28, 1962 (page 4) describes the final as the 220.
--     It also says both finalists were timed in 21.8, not 21.6. The time is left as it is here: check it against the state results first.
-- Old values: both rows had the event with key BOYS_OUTDOOR_200M. Times, places and points don't change.
-- WHAT IT CHANGES ON THE SITE: 21.60 stops being the boys 200M school record. The record becomes Blake Wilson's 22.59 (2021), and everyone
-- below moves up one place all-time.
-- Not moved: 100M in 10.9 at the "1962 Unknown Meet" (Heffelfinger) and the "1976 Unknown Meet" (Dave Kauf), and 110M hurdles in 14.7 at
-- the "1980 Unknown Meet" (D. Brinker). Their sources aren't known, so nothing says whether they were run in yards.
-- Run docs/migration_yard_events.sql first. Idempotent.
SET XACT_ABORT ON;
GO
-- Preview (read-only): the rows that will move.
SELECT p.Id AS PerformanceId, a.FirstName, a.LastName, m.Name AS Meet, m.[Date], e.EventKey AS OldEvent, 'BOYS_OUTDOOR_220Y' AS NewEvent, p.TimeSeconds
FROM Performances p
INNER JOIN Athletes a ON a.Id = p.AthleteId
INNER JOIN Meets m ON m.Id = p.MeetId
INNER JOIN Events e ON e.Id = p.EventId
WHERE a.FirstName = N'Bill' AND a.LastName = N'Heffelfinger' AND e.EventKey = 'BOYS_OUTDOOR_200M'
  AND m.Name IN (N'1960 Class A State Championships', N'1962 Class AA State Championships');
GO
BEGIN TRANSACTION;
DECLARE @yards INT = (SELECT Id FROM Events WHERE EventKey = 'BOYS_OUTDOOR_220Y');
IF @yards IS NULL THROW 50030, 'BOYS_OUTDOOR_220Y is missing: run docs/migration_yard_events.sql first', 1;
DECLARE @moved TABLE (Id INT);

UPDATE p SET EventId = @yards
OUTPUT INSERTED.Id INTO @moved
FROM Performances p
INNER JOIN Athletes a ON a.Id = p.AthleteId
INNER JOIN Meets m ON m.Id = p.MeetId
INNER JOIN Events e ON e.Id = p.EventId
WHERE a.FirstName = N'Bill' AND a.LastName = N'Heffelfinger' AND e.EventKey = 'BOYS_OUTDOOR_200M'
  AND m.Name IN (N'1960 Class A State Championships', N'1962 Class AA State Championships');

UPDATE me SET EventId = @yards FROM MeetEntries me INNER JOIN @moved x ON x.Id = me.PerformanceId;
IF (SELECT COUNT(*) FROM @moved) NOT IN (0, 2) THROW 50031, 'Expected 2 rows, or 0 when already moved; nothing was changed', 1;
COMMIT TRANSACTION;
GO
EXEC dbo.sp_RebuildLeaderboards;
GO
