-- December 2026 audit, B10: places at the 2019 Ravenna-Streetsboro Double Dual (2019-04-16) that contradict the marks.
-- Cause: dual-placings-ravenna-streetsboro.sql misread the result sheet (it took some seeds, heats and minutes for marks). The corrected
-- dual-ravenna-2-placings.sql ran later, but it only adds missing rows, so the 92 wrong ones stayed. This sets those to the corrected values.
-- The list below holds the old place and points next to the new ones. Team scores are stored separately and are not touched.
-- Run part 1 alone first. Idempotent: a row is changed only while it still has the old place. Relays were already right.
-- Expect 90 rows, not 92, if audit-2026-1-confirmed-fixes.sql ran first: it moves Bridgette Donahue's 100M to the seated event, which has no places.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DROP TABLE IF EXISTS #Fix;
CREATE TABLE #Fix (Gender INT, EventName NVARCHAR(100), Athlete NVARCHAR(200), School NVARCHAR(100), OldPlace INT, OldPoints DECIMAL(10,2), NewPlace INT, NewPoints DECIMAL(10,2));
INSERT INTO #Fix VALUES
    (1, N'100M', N'Blake Wilson', N'Ravenna', 21, 0, 1, 5),
    (1, N'100M', N'Blake Wilson', N'Streetsboro', 24, 0, 2, 3),
    (1, N'100M', N'Cade Cass', N'Ravenna', 18, 0, 8, 0),
    (1, N'100M', N'Cade Cass', N'Streetsboro', 19, 0, 13, 0),
    (1, N'100M', N'John Manzuk', N'Ravenna', 21, 0, 4, 0),
    (1, N'100M', N'John Manzuk', N'Streetsboro', 24, 0, 6, 0),
    (1, N'100M', N'Michael Williams', N'Ravenna', 21, 0, 2, 3),
    (1, N'100M', N'Michael Williams', N'Streetsboro', 24, 0, 4, 0),
    (1, N'200M', N'Asa Gynn', N'Ravenna', 19, 0, 13, 0),
    (1, N'200M', N'Asa Gynn', N'Streetsboro', 17, 0, 15, 0),
    (1, N'200M', N'Ben Kott', N'Ravenna', 23, 0, 14, 0),
    (1, N'200M', N'Ben Kott', N'Streetsboro', 21, 0, 16, 0),
    (1, N'200M', N'Blake Wilson', N'Ravenna', 23, 0, 1, 5),
    (1, N'200M', N'Blake Wilson', N'Streetsboro', 21, 0, 1, 5),
    (1, N'200M', N'Cade Cass', N'Ravenna', 19, 0, 6, 0),
    (1, N'200M', N'Cade Cass', N'Streetsboro', 17, 0, 8, 0),
    (1, N'200M', N'Caleb Hill', N'Ravenna', 19, 0, 21, 0),
    (1, N'200M', N'Caleb Hill', N'Streetsboro', 17, 0, 21, 0),
    (1, N'200M', N'Cole Yagersz', N'Ravenna', 15, 0, 7, 0),
    (1, N'200M', N'Cole Yagersz', N'Streetsboro', 13, 0, 9, 0),
    (1, N'200M', N'Emilio Rivera', N'Ravenna', 15, 0, 10, 0),
    (1, N'200M', N'Emilio Rivera', N'Streetsboro', 13, 0, 12, 0),
    (1, N'200M', N'Frank Stepp', N'Ravenna', 23, 0, 2, 3),
    (1, N'200M', N'Frank Stepp', N'Streetsboro', 21, 0, 4, 0),
    (1, N'200M', N'Grant Swain', N'Streetsboro', 13, 0, 17, 0),
    (1, N'200M', N'Joe Villoni', N'Ravenna', 11, 0, 23, 0),
    (1, N'200M', N'Joe Villoni', N'Streetsboro', 11, 0, 23, 0),
    (1, N'200M', N'Kevin Bittaker', N'Ravenna', 19, 0, 8, 0),
    (1, N'200M', N'Kevin Bittaker', N'Streetsboro', 17, 0, 11, 0),
    (1, N'200M', N'Luke Yuravak', N'Ravenna', 23, 0, 3, 1),
    (1, N'200M', N'Luke Yuravak', N'Streetsboro', 21, 0, 5, 0),
    (1, N'200M', N'Nick Ziegler', N'Ravenna', 23, 0, 4, 0),
    (1, N'200M', N'Nick Ziegler', N'Streetsboro', 21, 0, 7, 0),
    (1, N'300M Hurdles', N'Austin Ebaugh', N'Ravenna', 4, 0, 3, 1),
    (1, N'300M Hurdles', N'Austin Ebaugh', N'Streetsboro', 5, 0, 3, 1),
    (1, N'300M Hurdles', N'DeAnte Taylor', N'Ravenna', 4, 0, 2, 3),
    (1, N'300M Hurdles', N'DeAnte Taylor', N'Streetsboro', 5, 0, 2, 3),
    (1, N'400M', N'Cade Cass', N'Ravenna', 15, 0, 5, 0),
    (1, N'400M', N'Cade Cass', N'Streetsboro', 17, 0, 7, 0),
    (1, N'400M', N'Frank Stepp', N'Ravenna', 15, 0, 2, 3),
    (1, N'400M', N'Frank Stepp', N'Streetsboro', 17, 0, 2, 3),
    (1, N'400M', N'Nick Ziegler', N'Ravenna', 15, 0, 4, 0),
    (1, N'400M', N'Nick Ziegler', N'Streetsboro', 17, 0, 6, 0),
    (1, N'400M', N'Thomas Lormeau', N'Ravenna', 15, 0, 1, 5),
    (1, N'400M', N'Thomas Lormeau', N'Streetsboro', 17, 0, 1, 5),
    (1, N'Discus', N'Jake Kemp', N'Ravenna', 1, 5, 4, 0),
    (1, N'Discus', N'Jake Kemp', N'Streetsboro', 1, 5, 4, 0),
    (1, N'Long Jump', N'Jacob Nau', N'Ravenna', 1, 5, 2, 3),
    (1, N'Long Jump', N'Jacob Nau', N'Streetsboro', 1, 5, 2, 3),
    (1, N'Shot Put', N'Ethan Sterling', N'Ravenna', 1, 5, 2, 3),
    (1, N'Shot Put', N'Ethan Sterling', N'Streetsboro', 1, 5, 2, 3),
    (2, N'100M', N'Bridgette Donahue', N'Ravenna', 1, 5, 12, 0),
    (2, N'100M', N'Bridgette Donahue', N'Streetsboro', 1, 5, 15, 0),
    (2, N'100M', N'Elanna Lear', N'Streetsboro', 5, 0, 6, 0),
    (2, N'100M', N'Maddie Boltz', N'Ravenna', 9, 0, 3, 1),
    (2, N'100M', N'Maddie Boltz', N'Streetsboro', 10, 0, 2, 3),
    (2, N'100M', N'Nyah Hansen', N'Ravenna', 9, 0, 4, 0),
    (2, N'100M', N'Nyah Hansen', N'Streetsboro', 10, 0, 4, 0),
    (2, N'100M Hurdles', N'Elise Patton', N'Ravenna', 1, 5, 5, 0),
    (2, N'100M Hurdles', N'Elise Patton', N'Streetsboro', 1, 5, 7, 0),
    (2, N'100M Hurdles', N'Natalie Bailey', N'Ravenna', 5, 0, 3, 1),
    (2, N'100M Hurdles', N'Natalie Bailey', N'Streetsboro', 7, 0, 4, 0),
    (2, N'100M Hurdles', N'Paige Munchick', N'Ravenna', 5, 0, 1, 5),
    (2, N'100M Hurdles', N'Paige Munchick', N'Streetsboro', 7, 0, 2, 3),
    (2, N'200M', N'Elanna Lear', N'Ravenna', 4, 0, 6, 0),
    (2, N'200M', N'Elanna Lear', N'Streetsboro', 7, 0, 6, 0),
    (2, N'200M', N'Maddie Boltz', N'Ravenna', 4, 0, 3, 1),
    (2, N'200M', N'Maddie Boltz', N'Streetsboro', 7, 0, 3, 1),
    (2, N'200M', N'Nyah Hansen', N'Streetsboro', 7, 0, 5, 0),
    (2, N'300M Hurdles', N'Natalie Bailey', N'Ravenna', 5, 0, 2, 3),
    (2, N'300M Hurdles', N'Natalie Bailey', N'Streetsboro', 6, 0, 2, 3),
    (2, N'300M Hurdles', N'Paige Munchick', N'Ravenna', 5, 0, 1, 5),
    (2, N'300M Hurdles', N'Paige Munchick', N'Streetsboro', 6, 0, 1, 5),
    (2, N'400M', N'Arabella Polen', N'Ravenna', 2, 3, 4, 0),
    (2, N'400M', N'Arabella Polen', N'Streetsboro', 2, 3, 4, 0),
    (2, N'400M', N'Cydnei Miller', N'Ravenna', 2, 3, 5, 0),
    (2, N'400M', N'Cydnei Miller', N'Streetsboro', 2, 3, 5, 0),
    (2, N'400M', N'Emma Nagel', N'Ravenna', 2, 3, 3, 1),
    (2, N'400M', N'Emma Nagel', N'Streetsboro', 2, 3, 3, 1),
    (2, N'400M', N'Liv Wells', N'Ravenna', 2, 3, 6, 0),
    (2, N'400M', N'Liv Wells', N'Streetsboro', 2, 3, 6, 0),
    (2, N'Discus', N'Maddie Marshall', N'Ravenna', 1, 5, 2, 3),
    (2, N'Discus', N'Maddie Marshall', N'Streetsboro', 1, 5, 4, 0),
    (2, N'Long Jump', N'Arabella Polen', N'Ravenna', 1, 5, 3, 1),
    (2, N'Long Jump', N'Arabella Polen', N'Streetsboro', 1, 5, 4, 0),
    (2, N'Long Jump', N'Dana Thur', N'Ravenna', 1, 5, 2, 3),
    (2, N'Long Jump', N'Dana Thur', N'Streetsboro', 1, 5, 2, 3),
    (2, N'Shot Put', N'Maddie Marshall', N'Ravenna', 1, 5, 7, 0),
    (2, N'Shot Put', N'Maddie Marshall', N'Streetsboro', 1, 5, 6, 0),
    (2, N'Shot Put', N'Meagan Scheck', N'Streetsboro', 1, 5, 2, 3),
    (2, N'Shot Put', N'Megan Van Meter', N'Ravenna', 1, 5, 2, 3),
    (2, N'Shot Put', N'Megan Van Meter', N'Streetsboro', 1, 5, 4, 0);
GO
-- Part 1. Preview (read-only): expect 92 rows, or none once it has been run.
SELECT f.*, p.TimeSeconds, p.DistanceInches, mp.Id AS MeetPlacingId
FROM #Fix f
INNER JOIN Meets m ON m.Name = N'2019 Ravenna-Streetsboro Double Dual' AND CAST(m.[Date] AS date) = '2019-04-16'
INNER JOIN Events e ON e.Name = f.EventName AND e.Gender = f.Gender AND e.Environment = 1
INNER JOIN Athletes a ON a.FirstName + N' ' + a.LastName = f.Athlete
INNER JOIN Performances p ON p.MeetId = m.Id AND p.EventId = e.Id AND p.AthleteId = a.Id
INNER JOIN MeetPlacings mp ON mp.PerformanceId = p.Id AND mp.Place = f.OldPlace
INNER JOIN MeetParticipants t ON t.Id = mp.MeetParticipantId
INNER JOIN Schools s ON s.Id = t.SchoolId AND s.Name = f.School
ORDER BY f.Gender, f.EventName, f.School, f.NewPlace;
GO
-- Part 2. Apply.
BEGIN TRANSACTION;
UPDATE mp SET Place = f.NewPlace, FullPoints = f.NewPoints, SplitPoints = f.NewPoints
FROM #Fix f
INNER JOIN Meets m ON m.Name = N'2019 Ravenna-Streetsboro Double Dual' AND CAST(m.[Date] AS date) = '2019-04-16'
INNER JOIN Events e ON e.Name = f.EventName AND e.Gender = f.Gender AND e.Environment = 1
INNER JOIN Athletes a ON a.FirstName + N' ' + a.LastName = f.Athlete
INNER JOIN Performances p ON p.MeetId = m.Id AND p.EventId = e.Id AND p.AthleteId = a.Id
INNER JOIN MeetPlacings mp ON mp.PerformanceId = p.Id AND mp.Place = f.OldPlace
INNER JOIN MeetParticipants t ON t.Id = mp.MeetParticipantId
INNER JOIN Schools s ON s.Id = t.SchoolId AND s.Name = f.School;
PRINT CONCAT(@@ROWCOUNT, ' places corrected');
COMMIT TRANSACTION;
-- No rebuild needed: places are not part of ranks, records or percentiles.
GO
