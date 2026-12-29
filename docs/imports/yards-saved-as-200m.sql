-- Bill Heffelfinger's two state 220 yard results were saved as 200M, because the site had no races in yards. This moves them.
--   1960 Class A State Championships, 22.4, first. The Medina County Gazette of May 25, 1961 calls Heffelfinger the 1960 Class A 220 yard champion.
--   1962 Class AA State Championships, second. The OHSAA results (TF_1962.pdf) list the 220 yard dash, won in 21.8, so 21.6 can't be the
--     time of the runner-up. The Medina County Gazette of May 28, 1962 (page 4) says both were timed in 21.8. This corrects 21.6 to 21.8.
--     21.6 looks like the season's best, 21.7 in a heat at the Elyria district (Gazette, May 21, 1962, page 6), changed to 200 meters.
-- Old values: both rows had the event with key BOYS_OUTDOOR_200M. The 1962 time was 21.6. The 1960 time, and both places, don't change.
-- WHAT IT CHANGES ON THE SITE: 21.60 stops being the boys 200M school record. The record becomes Blake Wilson's 22.59 (2021), and everyone
-- below moves up one place all-time.
-- Not moved: Heffelfinger's 100M in 10.9 at the "1962 Unknown Meet". It's probably the 10.0 for 100 yards at the same district meet, which
-- comes to 10.9 for 100 meters. Also not moved: Dave Kauf's 100M in 10.9 ("1976 Unknown Meet") and D. Brinker's 110M hurdles in 14.7
-- ("1980 Unknown Meet"), whose sources aren't known.
-- Run docs/migration_yard_events.sql first. Idempotent.
SET XACT_ABORT ON;
GO
-- Preview (read-only): the rows that will move.
SELECT p.Id AS PerformanceId, a.FirstName, a.LastName, m.Name AS Meet, m.[Date], e.EventKey AS OldEvent, 'BOYS_OUTDOOR_220Y' AS NewEvent, p.TimeSeconds AS OldTime, CASE WHEN m.Name LIKE '1962%' THEN 21.8 ELSE p.TimeSeconds END AS NewTime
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

UPDATE p SET EventId = @yards, TimeSeconds = CASE WHEN m.Name LIKE '1962%' THEN 21.8 ELSE p.TimeSeconds END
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
