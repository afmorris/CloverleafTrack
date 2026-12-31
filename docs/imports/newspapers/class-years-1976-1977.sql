-- Three class years that were guesses (Tony, December 30, 2026). The papers show each of them competing a year or more later, so the year
-- becomes the last season they appear in, marked as an estimate. Needs docs/migration_newspaper_meets.sql first. Safe to run again.
--   Terry Bittner 1975 -> 1976   (The Lodi Advertiser, May 19, 1976)
--   Dave Kauf     1976 -> 1977   (The Lodi Advertiser, May 25, 1977)
--   G. Beshire    1976 -> 1977   (The Lodi Advertiser, May 25, 1977)
SET NOCOUNT ON; SET XACT_ABORT ON;
DECLARE @Y TABLE (FirstName NVARCHAR(100), LastName NVARCHAR(100), Old INT, New INT);
INSERT @Y VALUES (N'Terry', N'Bittner', 1975, 1976), (N'Dave', N'Kauf', 1976, 1977), (N'G.', N'Beshire', 1976, 1977);

SELECT a.Id, a.FirstName, a.LastName, a.GraduationYear AS Now, y.New FROM Athletes a JOIN @Y y ON y.FirstName = a.FirstName AND y.LastName = a.LastName AND a.GraduationYear = y.Old;

UPDATE a SET GraduationYear = y.New, GraduationYearIsEstimate = 1
FROM Athletes a JOIN @Y y ON y.FirstName = a.FirstName AND y.LastName = a.LastName AND a.GraduationYear = y.Old;

SELECT a.Id, a.FirstName, a.LastName, a.GraduationYear, a.GraduationYearIsEstimate FROM Athletes a JOIN @Y y ON y.FirstName = a.FirstName AND y.LastName = a.LastName;
