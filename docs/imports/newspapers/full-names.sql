-- Full first names for athletes who were on file with only an initial (Tony, December 30, 2026: always use the correct name).
-- Changes the address of their pages. Safe to run again.
--   G. Beshire    -> George Beshire   (The Lodi Advertiser, April 20 and May 25, 1977)
--   P. Clevidence -> Pat Clevidence   (The Lodi Advertiser, March 30 and April 20, 1977)
SET NOCOUNT ON; SET XACT_ABORT ON;
DECLARE @N TABLE (Old NVARCHAR(100), New NVARCHAR(100), LastName NVARCHAR(100));
INSERT @N VALUES (N'G.', N'George', N'Beshire'), (N'P.', N'Pat', N'Clevidence');

SELECT a.Id, a.FirstName, a.LastName, a.GraduationYear, n.New FROM Athletes a JOIN @N n ON n.LastName = a.LastName;
IF EXISTS (SELECT 1 FROM Athletes a JOIN @N n ON n.New = a.FirstName AND n.LastName = a.LastName JOIN Athletes o ON o.FirstName = n.Old AND o.LastName = n.LastName)
    THROW 50001, 'The full name is already on file as someone else', 1;

UPDATE a SET FirstName = n.New FROM Athletes a JOIN @N n ON n.Old = a.FirstName AND n.LastName = a.LastName;

SELECT a.Id, a.FirstName, a.LastName, a.GraduationYear FROM Athletes a JOIN @N n ON n.LastName = a.LastName;
