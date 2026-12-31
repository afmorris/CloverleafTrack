-- Bill Heffelfinger at the 1962 Elyria district meet, from the Medina County Gazette of May 21, 1962, page 6:
--   220 yards: 21.7 in the heats (a district record), then won the final on Saturday, May 19, in 22.3
--   100 yards: 10.0, second
-- The site had 100M in 10.9 under "1962 Unknown Meet". 10.0 for 100 yards comes to 10.9 for 100 meters and the paper calls it Heffelfinger's
-- fastest ever, so it's taken to be the same race, converted. That meet holds nothing else, so it becomes the district meet, and nothing is
-- deleted. The meet's page moves from /meets/1962-unknown-meet to /meets/1962-elyria-district-meet.
-- Old values: meet name "1962 Unknown Meet", date May 1, 1962 (made up); result BOYS_OUTDOOR_100M, 10.9. The preview shows the old HandTimed,
-- MeetType and LocationId. The paper doesn't name the track, so the location stays as it is.
-- WHAT IT CHANGES ON THE SITE: Heffelfinger leaves the 100M all-time list, where the mark was tied for 2nd. Dave Kauf's 10.90 (1976) becomes
-- the first 100M record on file.
-- Not included, also in the paper: the 880 yard relay, 1:36 (Longsdorf, Popovic, McPartland, Heffelfinger), and 13 team points.
-- Run docs/migration_yard_events.sql first. Idempotent.
SET XACT_ABORT ON;
GO
-- Preview (read-only): the result and meet that will change. Expect one row, or none when already done.
SELECT m.Id AS MeetId, m.Name AS OldMeet, m.[Date] AS OldDate, m.HandTimed AS OldHandTimed, m.MeetType AS OldMeetType, m.LocationId,
       p.Id AS PerformanceId, a.FirstName, a.LastName, e.EventKey AS OldEvent, p.TimeSeconds AS OldTime,
       (SELECT COUNT(*) FROM Performances x WHERE x.MeetId = m.Id) AS ResultsInMeetShouldBe1
FROM Performances p
INNER JOIN Athletes a ON a.Id = p.AthleteId
INNER JOIN Meets m ON m.Id = p.MeetId
INNER JOIN Events e ON e.Id = p.EventId
WHERE m.Name = N'1962 Unknown Meet' AND a.FirstName = N'Bill' AND a.LastName = N'Heffelfinger' AND e.EventKey = 'BOYS_OUTDOOR_100M';
GO
IF EXISTS (SELECT 1 FROM Meets WHERE Name = N'1962 Elyria District Meet')
    PRINT 'Already done; nothing was changed.';
ELSE
BEGIN
    BEGIN TRANSACTION;
    DECLARE @y100 INT = (SELECT Id FROM Events WHERE EventKey = 'BOYS_OUTDOOR_100Y');
    DECLARE @y220 INT = (SELECT Id FROM Events WHERE EventKey = 'BOYS_OUTDOOR_220Y');
    IF @y100 IS NULL OR @y220 IS NULL THROW 50040, 'The yard events are missing: run docs/migration_yard_events.sql first', 1;

    DECLARE @found TABLE (PerformanceId INT, MeetId INT, AthleteId INT);
    INSERT INTO @found
    SELECT p.Id, m.Id, a.Id
    FROM Performances p
    INNER JOIN Athletes a ON a.Id = p.AthleteId
    INNER JOIN Meets m ON m.Id = p.MeetId
    INNER JOIN Events e ON e.Id = p.EventId
    WHERE m.Name = N'1962 Unknown Meet' AND a.FirstName = N'Bill' AND a.LastName = N'Heffelfinger' AND e.EventKey = 'BOYS_OUTDOOR_100M'
      AND ABS(p.TimeSeconds - 10.9) < 0.001;
    IF (SELECT COUNT(*) FROM @found) <> 1 THROW 50041, 'Expected one 10.9 for Heffelfinger at the 1962 Unknown Meet; nothing was changed', 1;

    DECLARE @p100 INT, @meet INT, @athlete INT;
    SELECT @p100 = PerformanceId, @meet = MeetId, @athlete = AthleteId FROM @found;
    IF (SELECT COUNT(*) FROM Performances WHERE MeetId = @meet) <> 1 THROW 50042, 'The 1962 Unknown Meet has other results; nothing was changed', 1;

    UPDATE Meets SET Name = N'1962 Elyria District Meet', [Date] = '1962-05-19', HandTimed = 1, MeetType = 3 WHERE Id = @meet;

    UPDATE Performances SET EventId = @y100, TimeSeconds = 10.0 WHERE Id = @p100;
    UPDATE MeetEntries SET EventId = @y100 WHERE PerformanceId = @p100;
    DELETE FROM PersonalBestHistory WHERE PerformanceId = @p100;   -- it would still name the 100M
    DELETE FROM MeetPlacings WHERE PerformanceId = @p100;

    INSERT INTO Performances (AthleteId, MeetId, EventId, TimeSeconds) VALUES (@athlete, @meet, @y220, 21.7);
    DECLARE @p220 INT = SCOPE_IDENTITY();
    INSERT INTO PerformanceRounds (PerformanceId, [Round], TimeSeconds) VALUES (@p220, 1, 21.7), (@p220, 3, 22.3);

    INSERT INTO MeetPlacings (MeetId, PerformanceId, Place, FullPoints, SplitPoints) VALUES (@meet, @p100, 2, 0, 0), (@meet, @p220, 1, 0, 0);
    COMMIT TRANSACTION;
END
GO
EXEC dbo.sp_RebuildLeaderboards;
GO
-- Check: 100 yards 10.0 (2nd) and 220 yards 21.7 (1st, with rounds 21.7 and 22.3).
SELECT m.Name, m.[Date], e.EventKey, p.TimeSeconds, mp.Place, r.[Round], r.TimeSeconds AS RoundTime
FROM Performances p
INNER JOIN Meets m ON m.Id = p.MeetId
INNER JOIN Events e ON e.Id = p.EventId
LEFT JOIN MeetPlacings mp ON mp.PerformanceId = p.Id
LEFT JOIN PerformanceRounds r ON r.PerformanceId = p.Id
WHERE m.Name = N'1962 Elyria District Meet';
