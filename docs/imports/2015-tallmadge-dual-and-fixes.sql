-- Approved by Tony on December 27, 2026. Three things, in one transaction, with one leaderboard rebuild. Safe to run twice.
--
-- 1. Times. Three more lost zeros, each read on the meet's results page:
--      Luke Yuravak, 2022 Fairless Twilight 100M: 12.90 -> 12.09 (athletic.net 472651, 5th)
--      Dylan Bresnehan, 2023 Ravenna-Streetsboro 200M: 27.80 -> 27.08
--      Isaiah Kurtz, 2023 Nikki Reynolds 200M: 25.60 -> 25.06 (oh.milesplit.com/meets/538043, 20th in the prelims)
--    Five results that held the slower of prelim and final. The faster one is now the mark and both rounds are saved.
-- 2. Scott Sax and Maggie Moran, and their 2019 Smithie Frosh/Soph results (oh.milesplit.com/meets/359347).
--    THEIR CLASS YEAR IS A GUESS: no page gives a grade. The meet is for freshmen and sophomores, so it is 2022 or 2021. 2022 is used.
-- 3. The April 7, 2015 dual at Tallmadge (oh.milesplit.com/meets/203360). Places and points are the ones on the page.
--    Left out:
--      * Nine people who are not on file. Eight have no class year anywhere: Adrianna Thorne (200M 28.80, 3rd),
--        Cordia Drogell (200M 30.53, 400M 1:15.82), Alysa Tomion (200M 35.55), Victoria Watkins (800M 3:20.67),
--        Jordan Wendell (100M Hurdles 22.51), Lucy Grimm (Shot 21-05.50, Discus 56-08), Kirsten Phillips (Shot 16-07.25,
--        Discus 39-03.50), and Nicole Hortsman (no result). MileSplit has Patrick Andrews as class of 2018, but his winning
--        800M of 2:00.00 does not fit a freshman whose best 5K was 18:46.70, so it needs a check first.
--      * Girls 4x800M B, 1st in 10:25.00 (Drogell and Watkins ran on it), and girls 4x400M, 1st in 4:19.82 (one leg has no name).
--      * "DQ". The page prints it for everyone without a mark, field events included, so it does not mean disqualified.
--    The page has no team score, so none is saved.
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRANSACTION;

-- ===== 1. Times =====
DECLARE @t TABLE (D DATE, Meet NVARCHAR(200), Gender SMALLINT, EventName NVARCHAR(100), Last NVARCHAR(100), OldT FLOAT, NewT FLOAT, Prelim FLOAT NULL, Final FLOAT NULL);
INSERT INTO @t VALUES
    ('2022-05-06', N'2022 Fairless Twilight Invitational', 1, '100M', N'Yuravak', 12.9, 12.09, NULL, NULL),
    ('2023-04-04', N'2023 Ravenna-Streetsboro Double Dual', 1, '200M', N'Bresnehan', 27.8, 27.08, NULL, NULL),
    ('2023-04-29', N'2023 Nikki Reynolds Invitational', 1, '200M', N'Kurtz', 25.6, 25.06, NULL, NULL),
    (NULL, N'2018 PTC Track Championships', 1, '100M', N'Munchick', 11.73, 11.52, 11.52, 11.73),
    (NULL, N'2018 PTC Track Championships', 1, '400M', N'Stepp', 52.42, 52.12, 52.12, 52.42),
    (NULL, N'2018 PTC Track Championships', 2, '400M', N'Kurtz', 62.54, 60.85, 60.85, 62.54),
    (NULL, N'2018 PTC Track Championships', 2, '400M', N'Boltz', 65.93, 65.72, 65.72, 65.93),
    (NULL, N'2012 Division I District Track Meet', 1, '300M Hurdles', N'Vondriska', 40.83, 40.20, 40.83, 40.20);
DECLARE @m TABLE (PerformanceId INT, OldT FLOAT, NewT FLOAT, Prelim FLOAT NULL, Final FLOAT NULL);
INSERT INTO @m
SELECT p.Id, t.OldT, t.NewT, t.Prelim, t.Final
FROM @t t
JOIN Meets m ON LTRIM(RTRIM(REPLACE(m.Name, CHAR(9), ''))) = t.Meet AND (t.D IS NULL OR CAST(m.Date AS date) = t.D)
JOIN Events e ON e.Name = t.EventName AND e.Gender = t.Gender AND e.Environment = m.Environment
JOIN Performances p ON p.MeetId = m.Id AND p.EventId = e.Id AND (ABS(p.TimeSeconds - t.OldT) < 0.005 OR ABS(p.TimeSeconds - t.NewT) < 0.005)
JOIN Athletes a ON a.Id = p.AthleteId AND a.LastName = t.Last;
IF (SELECT COUNT(*) FROM @m) <> 8 OR (SELECT COUNT(DISTINCT PerformanceId) FROM @m) <> 8
    THROW 50000, 'A time to correct was not found exactly once. Nothing was saved.', 1;
UPDATE p SET TimeSeconds = m.NewT FROM Performances p JOIN @m m ON m.PerformanceId = p.Id WHERE ABS(p.TimeSeconds - m.OldT) < 0.005;
SELECT @@ROWCOUNT AS TimesFixed;
INSERT INTO PerformanceRounds (PerformanceId, Round, TimeSeconds)
SELECT m.PerformanceId, v.Round, v.T FROM @m m CROSS APPLY (VALUES (1, m.Prelim), (3, m.Final)) v(Round, T)
WHERE v.T IS NOT NULL AND NOT EXISTS (SELECT 1 FROM PerformanceRounds r WHERE r.PerformanceId = m.PerformanceId AND r.Round = v.Round);
SELECT @@ROWCOUNT AS RoundsAdded;

-- ===== 2. Scott Sax and Maggie Moran =====
IF NOT EXISTS (SELECT 1 FROM Athletes WHERE FirstName = N'Scott' AND LastName = N'Sax')
    INSERT INTO Athletes (FirstName, LastName, Gender, GraduationYear, IsActive) VALUES (N'Scott', N'Sax', 1, 2022, 0);
IF NOT EXISTS (SELECT 1 FROM Athletes WHERE FirstName = N'Maggie' AND LastName = N'Moran')
    INSERT INTO Athletes (FirstName, LastName, Gender, GraduationYear, IsActive) VALUES (N'Maggie', N'Moran', 2, 2022, 0);
IF (SELECT COUNT(*) FROM Meets WHERE Name LIKE '2019%Smithie%') <> 1 THROW 50000, 'The 2019 Smithie meet was not found exactly once.', 1;
DECLARE @s INT = (SELECT Id FROM Meets WHERE Name LIKE '2019%Smithie%');
DECLARE @sm TABLE (Gender SMALLINT, EventName NVARCHAR(100), First NVARCHAR(100), Last NVARCHAR(100), T FLOAT, Place INT);
INSERT INTO @sm VALUES (1, '100M', N'Scott', N'Sax', 13.40, 31), (1, '800M', N'Scott', N'Sax', 148.25, 10), (2, '100M', N'Maggie', N'Moran', 15.53, 12);
INSERT INTO Performances (AthleteId, MeetId, EventId, DistanceInches, TimeSeconds, SchoolRecord, SeasonBest, PersonalBest, ResultStatus)
SELECT a.Id, @s, e.Id, NULL, x.T, 0, 0, 0, 0
FROM @sm x JOIN Athletes a ON a.FirstName = x.First AND a.LastName = x.Last
JOIN Events e ON e.Name = x.EventName AND e.Gender = x.Gender AND e.Environment = 1
WHERE NOT EXISTS (SELECT 1 FROM Performances p WHERE p.MeetId = @s AND p.EventId = e.Id AND p.AthleteId = a.Id);
SELECT @@ROWCOUNT AS SmithieResultsAdded;
INSERT INTO MeetPlacings (MeetId, PerformanceId, MeetParticipantId, Place, FullPoints, SplitPoints)
SELECT @s, p.Id, NULL, x.Place, 0, 0
FROM @sm x JOIN Athletes a ON a.FirstName = x.First AND a.LastName = x.Last
JOIN Events e ON e.Name = x.EventName AND e.Gender = x.Gender AND e.Environment = 1
JOIN Performances p ON p.MeetId = @s AND p.EventId = e.Id AND p.AthleteId = a.Id
WHERE NOT EXISTS (SELECT 1 FROM MeetPlacings pl WHERE pl.PerformanceId = p.Id);

-- ===== 3. 2015 Tallmadge Dual =====
DECLARE @r TABLE (Gender SMALLINT, EventName NVARCHAR(100), First NVARCHAR(100), Last NVARCHAR(100), T FLOAT NULL, Inches FLOAT NULL, Place INT, Points DECIMAL(6,2));
INSERT INTO @r VALUES
    (2, '100M', N'Cassie', N'Grabowski', 14.04, NULL, 3, 1),
    (2, '100M', N'Emily', N'Meckley', 14.92, NULL, 6, 0),
    (2, '100M', N'Zoe', N'Riddile', 15.12, NULL, 7, 0),
    (2, '100M', N'Abby', N'Andrews', 15.25, NULL, 8, 0),
    (2, '100M', N'Shae', N'Cornett', 15.5, NULL, 9, 0),
    (2, '100M', N'Brianna', N'Gallagher', 16.84, NULL, 10, 0),
    (2, '200M', N'Sara', N'Keener', 30.53, NULL, 7, 0),
    (2, '200M', N'Lauren', N'Frank', 30.8, NULL, 9, 0),
    (2, '200M', N'Emily', N'Meckley', 31.24, NULL, 10, 0),
    (2, '200M', N'Adiyana', N'Trevino', 31.52, NULL, 11, 0),
    (2, '200M', N'Vickie', N'Andrews', 31.8, NULL, 12, 0),
    (2, '200M', N'Zoe', N'Riddile', 32.31, NULL, 16, 0),
    (2, '200M', N'Madison', N'Horner', 33.13, NULL, 17, 0),
    (2, '400M', N'Hannah', N'Swain', 62.47, NULL, 1, 5),
    (2, '400M', N'Lauren', N'Frank', 66.63, NULL, 3, 1),
    (2, '400M', N'Brianna', N'Gallagher', 71.07, NULL, 6, 0),
    (2, '400M', N'Abby', N'Andrews', 72.06, NULL, 7, 0),
    (2, '800M', N'Riley', N'Freeland', 155.28, NULL, 1, 5),
    (2, '800M', N'Erian', N'Hamilton', 158.53, NULL, 2, 3),
    (2, '800M', N'Anna', N'Winnicki', 170.32, NULL, 5, 0),
    (2, '1600M', N'Riley', N'Freeland', 333.76, NULL, 1, 5),
    (2, '1600M', N'Adriana', N'Jeziorski', 355.7, NULL, 4, 0),
    (2, '3200M', N'Kristen', N'Napholz', 758.0, NULL, 1, 5),
    (2, '3200M', N'Adriana', N'Jeziorski', 792.0, NULL, 3, 1),
    (2, '3200M', N'Vanessa', N'Rivera', 798.0, NULL, 4, 0),
    (2, '100M Hurdles', N'Cassie', N'Grabowski', 17.34, NULL, 2, 3),
    (2, '100M Hurdles', N'Megan', N'Brandt', 19.94, NULL, 5, 0),
    (2, '100M Hurdles', N'Vickie', N'Andrews', 21.62, NULL, 6, 0),
    (2, '300M Hurdles', N'Megan', N'Brandt', 61.12, NULL, 3, 1),
    (2, 'High Jump', N'Vickie', N'Andrews', NULL, 58.0, 1, 3),
    (2, 'High Jump', N'Emily', N'Meckley', NULL, 50.0, 7, 0),
    (2, 'Long Jump', N'Madison', N'Horner', NULL, 168.0, 3, 1),
    (2, 'Long Jump', N'Adiyana', N'Trevino', NULL, 126.0, 12, 0),
    (2, 'Long Jump', N'Lily', N'Sterling', NULL, 122.0, 13, 0),
    (2, 'Shot Put', N'Katelyn', N'Young', NULL, 386.0, 1, 5),
    (2, 'Shot Put', N'Harper', N'Owens', NULL, 357.5, 2, 3),
    (2, 'Shot Put', N'Lisa', N'Wangler', NULL, 356.5, 3, 1),
    (2, 'Shot Put', N'Lexi', N'Rhoads', NULL, 247.0, 11, 0),
    (2, 'Discus', N'Lisa', N'Wangler', NULL, 1113.0, 1, 5),
    (2, 'Discus', N'Katelyn', N'Young', NULL, 1108.0, 2, 3),
    (2, 'Discus', N'Harper', N'Owens', NULL, 709.0, 8, 0),
    (2, 'Discus', N'Lexi', N'Rhoads', NULL, 683.0, 9, 0),
    (1, '100M', N'Ryan', N'Powell', 12.09, NULL, 4, 0),
    (1, '100M', N'Jon', N'Nespeca', 12.73, NULL, 7, 0),
    (1, '100M', N'Austin', N'Mohler', 13.02, NULL, 8, 0),
    (1, '100M', N'Austin', N'Greer', 13.03, NULL, 9, 0),
    (1, '100M', N'Tate', N'Surrarrer', 13.11, NULL, 11, 0),
    (1, '100M', N'Chase', N'Combs', 13.17, NULL, 12, 0),
    (1, '100M', N'Rick', N'Patton', 13.94, NULL, 16, 0),
    (1, '100M', N'Dylan', N'Craig', 14.46, NULL, 17, 0),
    (1, '200M', N'Tyler', N'Slavens', 25.03, NULL, 3, 1),
    (1, '200M', N'Jacob', N'Scheck', 25.88, NULL, 5, 0),
    (1, '200M', N'Tristan', N'Vaughan', 26.02, NULL, 6, 0),
    (1, '200M', N'Zack', N'Munchick', 26.61, NULL, 8, 0),
    (1, '200M', N'Austin', N'Greer', 26.92, NULL, 9, 0),
    (1, '200M', N'Chase', N'Combs', 27.34, NULL, 10, 0),
    (1, '200M', N'Rick', N'Patton', 30.31, NULL, 12, 0),
    (1, '400M', N'Michael', N'Martin', 57.22, NULL, 2, 3),
    (1, '400M', N'Tristan', N'Vaughan', 57.96, NULL, 4, 0),
    (1, '800M', N'Estevan', N'Ortega', 135.0, NULL, 3, 1),
    (1, '1600M', N'Andrew', N'Jarrett', 293.79, NULL, 2, 3),
    (1, '1600M', N'Darren', N'Egner', 305.85, NULL, 3, 1),
    (1, '3200M', N'Andrew', N'Jarrett', 673.0, NULL, 2, 3),
    (1, '3200M', N'Eric', N'VanMeter', 683.0, NULL, 3, 1),
    (1, '110M Hurdles', N'Tate', N'Surrarrer', 19.81, NULL, 4, 0),
    (1, '110M Hurdles', N'Mark', N'Andrews', 21.94, NULL, 5, 0),
    (1, '300M Hurdles', N'Tate', N'Surrarrer', 49.18, NULL, 4, 0),
    (1, 'Pole Vault', N'Mark', N'Andrews', NULL, 108.0, 2, 3),
    (1, 'Pole Vault', N'Jacob', N'Scheck', NULL, 96.0, 3, 1),
    (1, 'Long Jump', N'Austin', N'Greer', NULL, 197.0, 3, 1),
    (1, 'Long Jump', N'Mark', N'Andrews', NULL, 193.0, 5, 0),
    (1, 'Long Jump', N'Austin', N'Mohler', NULL, 186.0, 6, 0),
    (1, 'Long Jump', N'Zack', N'Munchick', NULL, 175.5, 9, 0),
    (1, 'Shot Put', N'Corey', N'Jenkin', NULL, 399.0, 5, 0),
    (1, 'Shot Put', N'Dylan', N'Craig', NULL, 361.0, 7, 0),
    (1, 'Shot Put', N'Chase', N'Combs', NULL, 317.0, 10, 0),
    (1, 'Shot Put', N'Zach', N'Rendor', NULL, 247.0, 13, 0),
    (1, 'Discus', N'Jacob', N'Scheck', NULL, 1013.0, 6, 0),
    (1, 'Discus', N'Dylan', N'Craig', NULL, 904.0, 7, 0),
    (1, 'Discus', N'Corey', N'Jenkin', NULL, 901.0, 8, 0),
    (1, 'Discus', N'Zach', N'Rendor', NULL, 666.0, 12, 0);
DECLARE @rel TABLE (N INT, Gender SMALLINT, EventName NVARCHAR(100), T FLOAT, Place INT, Points DECIMAL(6,2));
INSERT INTO @rel VALUES
    (1, 2, '4x100M Relay', 55.75, 2, 0),
    (2, 2, '4x200M Relay', 115.36, 2, 0),
    (3, 2, '4x800M Relay', 633.09, 3, 0),
    (4, 1, '4x100M Relay', 49.21, 2, 0),
    (5, 1, '4x200M Relay', 98.23, 2, 0),
    (6, 1, '4x400M Relay', 230.05, 1, 5),
    (7, 1, '4x800M Relay', 556.54, 1, 5),
    (8, 1, '4x800M Relay', 557.84, 2, 0);
DECLARE @leg TABLE (N INT, Gender SMALLINT, First NVARCHAR(100), Last NVARCHAR(100));
INSERT INTO @leg VALUES
    (1, 2, N'Madison', N'Horner'),
    (1, 2, N'Cassie', N'Grabowski'),
    (1, 2, N'Taylor', N'Napholz'),
    (1, 2, N'Zoe', N'Riddile'),
    (2, 2, N'Hannah', N'Swain'),
    (2, 2, N'Zana', N'Ross'),
    (2, 2, N'Taylor', N'Napholz'),
    (2, 2, N'Madison', N'Horner'),
    (3, 2, N'Erian', N'Hamilton'),
    (3, 2, N'Adriana', N'Jeziorski'),
    (3, 2, N'Vanessa', N'Rivera'),
    (3, 2, N'Riley', N'Freeland'),
    (4, 1, N'Diego', N'Rivera'),
    (4, 1, N'Zack', N'Munchick'),
    (4, 1, N'Tate', N'Surrarrer'),
    (4, 1, N'Austin', N'Greer'),
    (5, 1, N'Diego', N'Rivera'),
    (5, 1, N'Tristan', N'Vaughan'),
    (5, 1, N'Ryan', N'Powell'),
    (5, 1, N'Tyler', N'Slavens'),
    (6, 1, N'Ryan', N'Powell'),
    (6, 1, N'Michael', N'Martin'),
    (6, 1, N'Tyler', N'Slavens'),
    (6, 1, N'Tristan', N'Vaughan'),
    (7, 1, N'Andrew', N'Jarrett'),
    (7, 1, N'Ben', N'Stefanko'),
    (7, 1, N'Jacob', N'Haschak'),
    (7, 1, N'Michael', N'Martin'),
    (8, 1, N'Darren', N'Egner'),
    (8, 1, N'Joe', N'Nespeca'),
    (8, 1, N'Matt', N'Butt'),
    (8, 1, N'Dillon', N'West');

DECLARE @i TABLE (AthleteId INT, EventId INT, T FLOAT NULL, Inches FLOAT NULL, Place INT, Points DECIMAL(6,2));
INSERT INTO @i SELECT a.Id, e.Id, r.T, r.Inches, r.Place, r.Points
FROM @r r JOIN Athletes a ON a.FirstName = r.First AND a.LastName = r.Last AND a.Gender = r.Gender AND a.GraduationYear BETWEEN 2014 AND 2018
JOIN Events e ON e.Name = r.EventName AND e.Gender = r.Gender AND e.Environment = 1;
IF (SELECT COUNT(*) FROM @i) <> 81 THROW 50000, 'An athlete or event was not found exactly once. Nothing was saved.', 1;
DECLARE @l TABLE (N INT, AthleteId INT);
INSERT INTO @l SELECT g.N, a.Id FROM @leg g JOIN Athletes a ON a.FirstName = g.First AND a.LastName = g.Last AND a.Gender = g.Gender AND a.GraduationYear BETWEEN 2014 AND 2018;
IF (SELECT COUNT(*) FROM @l) <> 32 THROW 50000, 'A relay runner was not found exactly once. Nothing was saved.', 1;
IF (SELECT COUNT(*) FROM Schools WHERE Name = N'Tallmadge' AND Deleted = 0) <> 1 THROW 50000, 'Tallmadge was not found exactly once in Schools.', 1;

IF NOT EXISTS (SELECT 1 FROM Meets WHERE Name = N'2015 Tallmadge Dual')
BEGIN
    IF NOT EXISTS (SELECT 1 FROM Locations WHERE Name = N'Tallmadge High School')
        INSERT INTO Locations (Name, City, State, Country) VALUES (N'Tallmadge High School', N'Tallmadge', N'OH', N'USA');
    DECLARE @season INT = (SELECT Id FROM Seasons WHERE '2015-04-07' BETWEEN StartDate AND EndDate);
    IF @season IS NULL THROW 50000, 'The 2015 season was not found.', 1;
    INSERT INTO Meets (Name, Date, LocationId, Environment, HandTimed, SeasonId, EntryStatus, MeetType, ScoringTemplateId, MeetLevel, OfficialResultsUrl)
    VALUES (N'2015 Tallmadge Dual', '2015-04-07', (SELECT Id FROM Locations WHERE Name = N'Tallmadge High School'), 1, 0, @season, 3, 1,
            (SELECT Id FROM ScoringTemplates WHERE Name = N'Dual Meet (5-3-1)'), 1, N'https://oh.milesplit.com/meets/203360');
    DECLARE @d INT = SCOPE_IDENTITY();
    INSERT INTO MeetParticipants (MeetId, SortOrder, SchoolId) SELECT @d, 0, Id FROM Schools WHERE Name = N'Tallmadge' AND Deleted = 0;
    DECLARE @mp INT = SCOPE_IDENTITY();

    INSERT INTO Performances (AthleteId, MeetId, EventId, DistanceInches, TimeSeconds, SchoolRecord, SeasonBest, PersonalBest, ResultStatus)
    SELECT AthleteId, @d, EventId, Inches, T, 0, 0, 0, 0 FROM @i;
    INSERT INTO MeetPlacings (MeetId, PerformanceId, MeetParticipantId, Place, FullPoints, SplitPoints)
    SELECT @d, p.Id, @mp, i.Place, i.Points, i.Points FROM @i i JOIN Performances p ON p.MeetId = @d AND p.EventId = i.EventId AND p.AthleteId = i.AthleteId;

    DECLARE @n INT = 1, @p INT;
    WHILE @n <= 8
    BEGIN
        INSERT INTO Performances (AthleteId, MeetId, EventId, DistanceInches, TimeSeconds, SchoolRecord, SeasonBest, PersonalBest, ResultStatus)
        SELECT NULL, @d, e.Id, NULL, r.T, 0, 0, 0, 0 FROM @rel r JOIN Events e ON e.Name = r.EventName AND e.Gender = r.Gender AND e.Environment = 1 WHERE r.N = @n;
        IF @@ROWCOUNT <> 1 THROW 50000, 'A relay event was not found exactly once.', 1;
        SET @p = SCOPE_IDENTITY();
        INSERT INTO PerformanceAthletes (PerformanceId, AthleteId) SELECT @p, AthleteId FROM @l WHERE N = @n;
        INSERT INTO MeetPlacings (MeetId, PerformanceId, MeetParticipantId, Place, FullPoints, SplitPoints)
        SELECT @d, @p, @mp, Place, Points, Points / 4 FROM @rel WHERE N = @n;
        SET @n += 1;
    END
END

EXEC sp_RebuildLeaderboards;
COMMIT;

SELECT COUNT(*) AS DualResults_89, SUM(CASE WHEN p.AthleteId IS NULL THEN 1 ELSE 0 END) AS Relays_8,
       (SELECT COUNT(*) FROM MeetPlacings pl JOIN Meets m2 ON m2.Id = pl.MeetId WHERE m2.Name = N'2015 Tallmadge Dual') AS Placings_89
FROM Performances p JOIN Meets m ON m.Id = p.MeetId WHERE m.Name = N'2015 Tallmadge Dual';
SELECT a.LastName, m.Name, p.TimeSeconds, (SELECT STRING_AGG(CONCAT(r.Round, ':', r.TimeSeconds), ' ') FROM PerformanceRounds r WHERE r.PerformanceId = p.Id) AS Rounds
FROM @m x JOIN Performances p ON p.Id = x.PerformanceId JOIN Athletes a ON a.Id = p.AthleteId JOIN Meets m ON m.Id = p.MeetId;
