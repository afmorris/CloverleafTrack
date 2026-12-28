-- Class years Tony asked to be filled in with sensible values (December 27, 2026). THESE ARE ESTIMATES, not from any source.
--   * Adiyana Trevino and Lily Sterling: 2014 -> 2015. Both have results in spring 2014 and April 2015 and none later.
--   * Seven athletes from the April 7, 2015 dual at Tallmadge who were not on file: class of 2018 (freshmen that spring),
--     because no other season has a result for them. Their results are added here, with the girls 4x800M B relay (1st, 10:25.00).
--   * Scott Sax and Maggie Moran keep 2022 (2015-tallmadge-dual-and-fixes.sql), also an estimate.
-- Still left out: Nicole Hortsman (no result) and Patrick Andrews (class of 2018 on MileSplit, but the 800M of 2:00.00 is doubtful).
-- Results, places and points: oh.milesplit.com/meets/203360. Safe to run twice.
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRANSACTION;

IF (SELECT COUNT(*) FROM Athletes WHERE Gender = 2 AND GraduationYear IN (2014, 2015) AND ((FirstName = N'Adiyana' AND LastName = N'Trevino') OR (FirstName = N'Lily' AND LastName = N'Sterling'))) <> 2
    THROW 50000, 'Trevino and Sterling were not each found once.', 1;
UPDATE Athletes SET GraduationYear = 2015
WHERE Gender = 2 AND GraduationYear = 2014 AND ((FirstName = N'Adiyana' AND LastName = N'Trevino') OR (FirstName = N'Lily' AND LastName = N'Sterling'));
SELECT @@ROWCOUNT AS YearsChanged;

DECLARE @d INT = (SELECT Id FROM Meets WHERE Name = N'2015 Tallmadge Dual' AND CAST(Date AS date) = '2015-04-07');
DECLARE @mp INT = (SELECT Id FROM MeetParticipants WHERE MeetId = @d AND Deleted = 0);
IF @d IS NULL OR @mp IS NULL THROW 50000, 'The 2015 Tallmadge dual was not found.', 1;

DECLARE @a TABLE (First NVARCHAR(100), Last NVARCHAR(100));
INSERT INTO @a VALUES (N'Adrianna', N'Thorne'), (N'Cordia', N'Drogell'), (N'Alysa', N'Tomion'), (N'Victoria', N'Watkins'),
    (N'Jordan', N'Wendell'), (N'Lucy', N'Grimm'), (N'Kirsten', N'Phillips');
INSERT INTO Athletes (FirstName, LastName, Gender, GraduationYear, IsActive)
SELECT First, Last, 2, 2018, 0 FROM @a x WHERE NOT EXISTS (SELECT 1 FROM Athletes a WHERE a.FirstName = x.First AND a.LastName = x.Last AND a.Gender = 2);
SELECT @@ROWCOUNT AS AthletesAdded;

DECLARE @r TABLE (EventName NVARCHAR(100), Last NVARCHAR(100), T FLOAT NULL, Inches FLOAT NULL, Place INT, Points DECIMAL(6,2));
INSERT INTO @r VALUES
    ('200M', N'Thorne', 28.80, NULL, 3, 1),
    ('200M', N'Drogell', 30.53, NULL, 7, 0),
    ('200M', N'Tomion', 35.55, NULL, 18, 0),
    ('400M', N'Drogell', 75.82, NULL, 9, 0),
    ('800M', N'Watkins', 200.67, NULL, 6, 0),
    ('100M Hurdles', N'Wendell', 22.51, NULL, 7, 0),
    ('Shot Put', N'Grimm', NULL, 257.5, 10, 0),
    ('Shot Put', N'Phillips', NULL, 199.25, 13, 0),
    ('Discus', N'Grimm', NULL, 680, 10, 0),
    ('Discus', N'Phillips', NULL, 471.5, 13, 0);
DECLARE @i TABLE (AthleteId INT, EventId INT, T FLOAT NULL, Inches FLOAT NULL, Place INT, Points DECIMAL(6,2));
INSERT INTO @i SELECT a.Id, e.Id, r.T, r.Inches, r.Place, r.Points
FROM @r r JOIN @a x ON x.Last = r.Last JOIN Athletes a ON a.FirstName = x.First AND a.LastName = x.Last AND a.Gender = 2
JOIN Events e ON e.Name = r.EventName AND e.Gender = 2 AND e.Environment = 1;
IF (SELECT COUNT(*) FROM @i) <> 10 THROW 50000, 'An athlete or event was not found exactly once. Nothing was saved.', 1;
INSERT INTO Performances (AthleteId, MeetId, EventId, DistanceInches, TimeSeconds, SchoolRecord, SeasonBest, PersonalBest, ResultStatus)
SELECT AthleteId, @d, EventId, Inches, T, 0, 0, 0, 0 FROM @i i
WHERE NOT EXISTS (SELECT 1 FROM Performances p WHERE p.MeetId = @d AND p.EventId = i.EventId AND p.AthleteId = i.AthleteId);
SELECT @@ROWCOUNT AS ResultsAdded;
INSERT INTO MeetPlacings (MeetId, PerformanceId, MeetParticipantId, Place, FullPoints, SplitPoints)
SELECT @d, p.Id, @mp, i.Place, i.Points, i.Points FROM @i i JOIN Performances p ON p.MeetId = @d AND p.EventId = i.EventId AND p.AthleteId = i.AthleteId
WHERE NOT EXISTS (SELECT 1 FROM MeetPlacings pl WHERE pl.PerformanceId = p.Id);

DECLARE @e INT = (SELECT Id FROM Events WHERE Name = '4x800M Relay' AND Gender = 2 AND Environment = 1), @p INT;
IF NOT EXISTS (SELECT 1 FROM Performances WHERE MeetId = @d AND EventId = @e AND ABS(TimeSeconds - 625) < 0.005)
BEGIN
    INSERT INTO Performances (AthleteId, MeetId, EventId, DistanceInches, TimeSeconds, SchoolRecord, SeasonBest, PersonalBest, ResultStatus)
    VALUES (NULL, @d, @e, NULL, 625, 0, 0, 0, 0);
    SET @p = SCOPE_IDENTITY();
    INSERT INTO PerformanceAthletes (PerformanceId, AthleteId)
    SELECT @p, Id FROM Athletes WHERE Gender = 2 AND ((FirstName = N'Cordia' AND LastName = N'Drogell') OR (FirstName = N'Katelyn' AND LastName = N'Malena')
        OR (FirstName = N'Kristen' AND LastName = N'Napholz') OR (FirstName = N'Victoria' AND LastName = N'Watkins'));
    IF @@ROWCOUNT <> 4 THROW 50000, 'The relay runners were not found. Nothing was saved.', 1;
    INSERT INTO MeetPlacings (MeetId, PerformanceId, MeetParticipantId, Place, FullPoints, SplitPoints) VALUES (@d, @p, @mp, 1, 5, 1.25);
END

EXEC sp_RebuildLeaderboards;
COMMIT;
SELECT COUNT(*) AS DualResults_100, (SELECT COUNT(*) FROM MeetPlacings WHERE MeetId = @d) AS Placings_100 FROM Performances WHERE MeetId = @d;
SELECT FirstName, LastName, GraduationYear FROM Athletes WHERE LastName IN (N'Trevino', N'Tomion', N'Drogell', N'Grimm', N'Sax', N'Moran')
    OR (FirstName = N'Lily' AND LastName = N'Sterling') OR (GraduationYear = 2018 AND LastName IN (N'Thorne', N'Watkins', N'Wendell', N'Phillips'));
