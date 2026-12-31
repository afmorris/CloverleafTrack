-- Corrections to newspaper meets already on the site, from reading the rest of the pages (December 31, 2026).
-- Run it before 1961-1965.sql and 1970-1977.sql: they add the rest and expect these to be right. Safe to run again.
--
-- Names, as most papers print them (Tony, December 30, 2026: always use the correct name). Changes the address of their pages.
--   John Rhodes -> John Rhoads, Chuck Grimm -> Chuck Grim, Dan Richards -> Dan Richard
--   Rick Morton -> Rich Morgan   his only result is fourth in the pole vault at the 1974 Wooster Night Relays; Rich Morgan vaulted that spring
-- 1961 Buckeye Dual, Buckeye 62 Cloverleaf 57, was a triangular with Highland: Buckeye 62 1/3, Cloverleaf 57 2/3, Highland 16 1/3.
--   Becomes 1961 Buckeye-Highland Triangular, with no opponent and no dual points (they were 5 for each of its four wins).
-- Team score: 1974 Buckeye Dual 71-54 -> 73-54 (the places add up to 73).
-- Marks (old -> new):
--   1961 Medina Dual    100 Yards  Bill Heffelfinger  10.0 -> 10.6
--   1972 Kent District  Shot Put   Jim Ross           51-08 -> 51-08.50
--   1973 Wooster Dual   Shot Put   Scott Chrislip     44-07 -> 44-07.75
--   1973 Brunswick Dual Shot Put   Scott Chrislip     44-10 -> 44-10.50
--   1973 Brunswick Dual Long Jump  Roger Bates        18-11 -> 18-11.50
--   1974 Wooster Dual   Shot Put   Josh Brown         45-02 -> 45-00.50
-- Given to the wrong person:
--   880 Yards on April 21 (second) and April 27, 1965 (first, 2:15.0): Tim Brown -> Terry Brown
--   440 Yards at the 1973 Wooster (first, 53.8), Brunswick (second) and Triway (second) duals: Jim Hewit -> Dave Hewit
SET NOCOUNT ON; SET XACT_ABORT ON;

CREATE TABLE #Names (OldFirst NVARCHAR(100) COLLATE DATABASE_DEFAULT, OldLast NVARCHAR(100) COLLATE DATABASE_DEFAULT, NewFirst NVARCHAR(100) COLLATE DATABASE_DEFAULT, NewLast NVARCHAR(100) COLLATE DATABASE_DEFAULT);
INSERT #Names VALUES (N'John', N'Rhodes', N'John', N'Rhoads'), (N'Chuck', N'Grimm', N'Chuck', N'Grim'), (N'Dan', N'Richards', N'Dan', N'Richard'), (N'Rick', N'Morton', N'Rich', N'Morgan');

CREATE TABLE #Marks (Day DATE, Event NVARCHAR(200) COLLATE DATABASE_DEFAULT, LastName NVARCHAR(100) COLLATE DATABASE_DEFAULT, OldMark FLOAT, NewMark FLOAT);
INSERT #Marks VALUES ('1961-05-05', N'100 Yards', N'Heffelfinger', 10.0, 10.6), ('1972-05-20', N'Shot Put', N'Ross', 620, 620.5), ('1973-03-27', N'Shot Put', N'Chrislip', 535, 535.75),
    ('1973-04-12', N'Shot Put', N'Chrislip', 538, 538.5), ('1973-04-12', N'Long Jump', N'Bates', 227, 227.5), ('1974-04-23', N'Shot Put', N'Brown', 542, 540.5);

CREATE TABLE #People (Day DATE, Event NVARCHAR(200) COLLATE DATABASE_DEFAULT, OldFirst NVARCHAR(100) COLLATE DATABASE_DEFAULT, NewFirst NVARCHAR(100) COLLATE DATABASE_DEFAULT, LastName NVARCHAR(100) COLLATE DATABASE_DEFAULT, Yr INT);
INSERT #People VALUES ('1965-04-21', N'880 Yards', N'Tim', N'Terry', N'Brown', 1965), ('1965-04-27', N'880 Yards', N'Tim', N'Terry', N'Brown', 1965),
    ('1973-03-27', N'440 Yards', N'Jim', N'Dave', N'Hewit', 1973), ('1973-04-12', N'440 Yards', N'Jim', N'Dave', N'Hewit', 1973), ('1973-04-16', N'440 Yards', N'Jim', N'Dave', N'Hewit', 1973);

-- What this will change. Everyone here has an estimated class year, which is what tells them from anyone else with the name.
SELECT a.Id, a.FirstName, a.LastName, n.NewFirst, n.NewLast FROM Athletes a JOIN #Names n ON n.OldFirst = a.FirstName AND n.OldLast = a.LastName WHERE a.GraduationYearIsEstimate = 1;
SELECT p.Id AS PerformanceId, m.Name, c.Event, a.FirstName, a.LastName, c.OldMark, c.NewMark INTO #M
FROM #Marks c JOIN Meets m ON CAST(m.Date AS date) = c.Day JOIN Performances p ON p.MeetId = m.Id JOIN Events e ON e.Id = p.EventId AND e.Name = c.Event
JOIN Athletes a ON a.Id = p.AthleteId AND a.LastName = c.LastName WHERE ABS(ISNULL(p.TimeSeconds, p.DistanceInches) - c.OldMark) < 0.001;
SELECT * FROM #M;
SELECT p.Id AS PerformanceId, m.Name, c.* INTO #P
FROM #People c JOIN Meets m ON CAST(m.Date AS date) = c.Day JOIN Performances p ON p.MeetId = m.Id JOIN Events e ON e.Id = p.EventId AND e.Name = c.Event
JOIN Athletes a ON a.Id = p.AthleteId AND a.FirstName = c.OldFirst AND a.LastName = c.LastName AND a.GraduationYearIsEstimate = 1;
SELECT * FROM #P;
DECLARE @Triangular INT = (SELECT Id FROM Meets WHERE Name = N'1961 Buckeye Dual' AND CAST(Date AS date) = '1961-04-20');
DECLARE @Buckeye1974 INT = (SELECT Id FROM Meets WHERE Name = N'1974 Buckeye Dual' AND CAST(Date AS date) = '1974-04-15');
SELECT m.Name, t.OurScore, t.OpponentScore FROM MeetTeamResults t JOIN Meets m ON m.Id = t.MeetId WHERE t.MeetId = @Triangular OR (t.MeetId = @Buckeye1974 AND t.OurScore = 71);

BEGIN TRANSACTION;

IF EXISTS (SELECT 1 FROM #Names n JOIN Athletes o ON o.FirstName = n.OldFirst AND o.LastName = n.OldLast AND o.GraduationYearIsEstimate = 1
           JOIN Athletes a ON a.FirstName = n.NewFirst AND a.LastName = n.NewLast)
    THROW 50001, 'The new name is already on file as someone else', 1;
UPDATE a SET FirstName = n.NewFirst, LastName = n.NewLast FROM Athletes a JOIN #Names n ON n.OldFirst = a.FirstName AND n.OldLast = a.LastName WHERE a.GraduationYearIsEstimate = 1;

UPDATE p SET TimeSeconds = CASE WHEN p.TimeSeconds IS NULL THEN NULL ELSE c.NewMark END, DistanceInches = CASE WHEN p.DistanceInches IS NULL THEN NULL ELSE c.NewMark END
FROM Performances p JOIN #M c ON c.PerformanceId = p.Id;

INSERT Athletes (FirstName, LastName, Gender, GraduationYear, IsActive, GraduationYearIsEstimate)
SELECT DISTINCT c.NewFirst, c.LastName, 1, c.Yr, 0, 1 FROM #P c
WHERE NOT EXISTS (SELECT 1 FROM Athletes a WHERE a.FirstName = c.NewFirst AND a.LastName = c.LastName AND a.GraduationYearIsEstimate = 1);
UPDATE p SET AthleteId = a.Id FROM Performances p JOIN #P c ON c.PerformanceId = p.Id JOIN Athletes a ON a.FirstName = c.NewFirst AND a.LastName = c.LastName AND a.GraduationYearIsEstimate = 1;

UPDATE MeetTeamResults SET OurScore = 73 WHERE MeetId = @Buckeye1974 AND OurScore = 71;

IF @Triangular IS NOT NULL
BEGIN
    UPDATE g SET MeetParticipantId = NULL, FullPoints = 0, SplitPoints = 0 FROM MeetPlacings g WHERE g.MeetId = @Triangular;
    UPDATE MeetTeamResults SET OpponentMeetParticipantId = NULL, OurScore = 57.67, OpponentScore = NULL, Place = 2, FieldSize = 3 WHERE MeetId = @Triangular;
    DELETE MeetParticipants WHERE MeetId = @Triangular;
    UPDATE Meets SET Name = N'1961 Buckeye-Highland Triangular', MeetType = 3, ScoringTemplateId = NULL WHERE Id = @Triangular;
END;

EXEC sp_RebuildLeaderboards;
COMMIT;

SELECT a.Id, a.FirstName, a.LastName, a.GraduationYear FROM Athletes a WHERE a.GraduationYearIsEstimate = 1
    AND (EXISTS (SELECT 1 FROM #Names n WHERE n.NewFirst = a.FirstName AND n.NewLast = a.LastName) OR EXISTS (SELECT 1 FROM #People c WHERE c.NewFirst = a.FirstName AND c.LastName = a.LastName));
SELECT m.Name, m.MeetType, t.OurScore, t.OpponentScore, t.Place, t.FieldSize FROM MeetTeamResults t JOIN Meets m ON m.Id = t.MeetId
WHERE m.Name IN (N'1961 Buckeye-Highland Triangular', N'1974 Buckeye Dual');
DROP TABLE #Names, #Marks, #People, #M, #P;
