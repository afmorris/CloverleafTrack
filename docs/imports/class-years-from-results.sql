-- Class years that were guesses and can't be right, or that a newspaper settles (Tony, December 31, 2026: update all that make sense).
-- Run it after newspapers/1970-1977.sql. Safe to run again: a row is changed only while it still has the old year.
--
-- 1. A newspaper prints the grade, so the year is no longer an estimate:
--      John Rhoads 1975 -> 1976 (sophomore in 1974), Phil Schoenberger 1965 -> 1966 (junior in 1965)
--      Same year, estimate removed: Rick McGhee 1964, Mark Chestnutwood, Rick Fulton and Ivan Reed 1974, Terry Bittner 1976,
--      Scott Snell and Mike Kindall 1977
-- 2. George Beshire 1977 -> 1978, still an estimate: the Lodi Advertiser calls his 1976 long jump a sophomore record.
-- 3. Results after the class year. It becomes the last season they competed in, marked as an estimate. Old year on the left of each line below.
--
-- Left alone: Devon Neal (2007). His only later result is one relay in April 2009, with nothing in 2008, so the relay may be someone else's.
SET NOCOUNT ON; SET XACT_ABORT ON;

CREATE TABLE #Y (FirstName NVARCHAR(100) COLLATE DATABASE_DEFAULT, LastName NVARCHAR(100) COLLATE DATABASE_DEFAULT, OldYear INT, NewYear INT, Estimate BIT);
INSERT #Y VALUES
    (N'John', N'Rhoads', 1975, 1976, 0), (N'Phil', N'Schoenberger', 1965, 1966, 0), (N'Rick', N'McGhee', 1964, 1964, 0),
    (N'Mark', N'Chestnutwood', 1974, 1974, 0), (N'Rick', N'Fulton', 1974, 1974, 0), (N'Ivan', N'Reed', 1974, 1974, 0),
    (N'Terry', N'Bittner', 1976, 1976, 0), (N'Scott', N'Snell', 1977, 1977, 0), (N'Mike', N'Kindall', 1977, 1977, 0),
    (N'George', N'Beshire', 1977, 1978, 1),
    (N'Lori', N'Boak', 1988, 1989, 1), (N'Cathy', N'Cartwright', 1988, 1989, 1), (N'Beth', N'Clevenger', 1988, 1989, 1),
    (N'Kathy', N'Drogell', 1988, 1989, 1), (N'Amanda', N'Fike', 1988, 1989, 1), (N'Candy', N'Green', 1988, 1989, 1),
    (N'Lindy', N'Harvey', 1988, 1989, 1), (N'Lisa', N'Merencky', 1988, 1989, 1), (N'Cindy', N'Muhlbach', 1988, 1989, 1),
    (N'Michelle', N'Stewart', 1988, 1989, 1), (N'Jenny', N'Stupica', 1988, 1989, 1), (N'Janet', N'Stupica', 1988, 1989, 1),
    (N'Carrie', N'Weiss', 1988, 1989, 1),
    (N'Kim', N'Malarkey', 1990, 1991, 1), (N'Charles', N'Massie', 1993, 1994, 1), (N'Taylor', N'Harrington', 2005, 2006, 1),
    (N'Caitlyn', N'Kilkenny', 2006, 2007, 1), (N'Mitch', N'McConahay', 2006, 2007, 1),
    (N'Greg', N'Hill', 2006, 2008, 1), (N'Lauren', N'McDermott', 2006, 2008, 1), (N'Adam', N'Wanter', 2006, 2008, 1),
    (N'Leah', N'Geissman', 2007, 2008, 1), (N'Rachel', N'Gokey', 2007, 2008, 1), (N'Francesca', N'Luppino', 2007, 2008, 1),
    (N'Taylor', N'Riggs', 2007, 2008, 1), (N'Billy', N'Simpson', 2007, 2008, 1), (N'Ellen', N'Weeks', 2007, 2008, 1),
    (N'Amanda', N'Woodhall', 2007, 2008, 1), (N'Amanda', N'Kalain', 2009, 2010, 1), (N'Courtney', N'Andel', 2012, 2013, 1);

-- What this will change
SELECT a.Id, a.FirstName, a.LastName, a.GraduationYear AS Now, y.NewYear, a.GraduationYearIsEstimate AS EstimateNow, y.Estimate AS EstimateAfter
FROM #Y y JOIN Athletes a ON a.FirstName = y.FirstName AND a.LastName = y.LastName AND a.GraduationYear = y.OldYear
WHERE a.GraduationYear <> y.NewYear OR a.GraduationYearIsEstimate <> y.Estimate ORDER BY y.NewYear, a.LastName;
-- Should be empty: names not found exactly once
SELECT y.FirstName, y.LastName, COUNT(a.Id) AS Found FROM #Y y LEFT JOIN Athletes a ON a.FirstName = y.FirstName AND a.LastName = y.LastName AND a.GraduationYear IN (y.OldYear, y.NewYear)
GROUP BY y.FirstName, y.LastName HAVING COUNT(a.Id) <> 1;

BEGIN TRANSACTION;
IF EXISTS (SELECT 1 FROM #Y y LEFT JOIN Athletes a ON a.FirstName = y.FirstName AND a.LastName = y.LastName AND a.GraduationYear IN (y.OldYear, y.NewYear)
           GROUP BY y.FirstName, y.LastName HAVING COUNT(a.Id) <> 1)
    THROW 50001, 'An athlete was not found exactly once', 1;
UPDATE a SET GraduationYear = y.NewYear, GraduationYearIsEstimate = y.Estimate
FROM #Y y JOIN Athletes a ON a.FirstName = y.FirstName AND a.LastName = y.LastName AND a.GraduationYear = y.OldYear
WHERE a.GraduationYear <> y.NewYear OR a.GraduationYearIsEstimate <> y.Estimate;
SELECT @@ROWCOUNT AS Changed;
COMMIT;

-- Should list only Devon Neal: results after the class year
SELECT DISTINCT a.FirstName, a.LastName, a.GraduationYear FROM Athletes a
JOIN (SELECT AthleteId, MeetId FROM Performances WHERE AthleteId IS NOT NULL
      UNION SELECT pa.AthleteId, p.MeetId FROM PerformanceAthletes pa JOIN Performances p ON p.Id = pa.PerformanceId) r ON r.AthleteId = a.Id
JOIN Meets m ON m.Id = r.MeetId WHERE m.Date >= DATEFROMPARTS(a.GraduationYear, 7, 1);
DROP TABLE #Y;
