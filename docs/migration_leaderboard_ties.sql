-- A tied best belongs to the first meet it was done at (December 2026 audit, A9).
-- sp_RebuildLeaderboards keeps one mark per athlete per event, and one per relay event. When the best was done twice it kept either one, so
-- the all-time badge could sit on a different meet than the PR. This adds the meet date, then the Id, to both orderings.
-- Patches the live procedure, because docs/schema.sql is not one runnable script. Idempotent. Run it BEFORE deploying.
SET XACT_ABORT ON;
GO
-- Preview (read-only): bests done more than once, where the all-time place will move to an earlier meet.
WITH Marks AS (
    SELECT p.Id, p.EventId, p.AthleteId, m.[Date], m.Name AS MeetName, p.TimeSeconds, p.DistanceInches, lb.[Rank],
           RANK() OVER (PARTITION BY p.EventId, COALESCE(p.AthleteId, -1) ORDER BY p.TimeSeconds, p.DistanceInches DESC) AS Best,
           ROW_NUMBER() OVER (PARTITION BY p.EventId, COALESCE(p.AthleteId, -1) ORDER BY p.TimeSeconds, p.DistanceInches DESC, m.[Date], p.Id) AS FirstBest
    FROM Performances p
    INNER JOIN Meets m ON m.Id = p.MeetId
    LEFT JOIN Leaderboards lb ON lb.PerformanceId = p.Id
    WHERE p.TimeSeconds IS NOT NULL OR p.DistanceInches IS NOT NULL
)
SELECT e.EventKey, a.FirstName, a.LastName, COALESCE(old.TimeSeconds, old.DistanceInches) AS Mark, old.[Rank], old.MeetName AS OldMeet, new.MeetName AS NewMeet, new.[Date] AS NewDate
FROM Marks old
INNER JOIN Marks new ON new.EventId = old.EventId AND COALESCE(new.AthleteId, -1) = COALESCE(old.AthleteId, -1) AND new.FirstBest = 1
INNER JOIN Events e ON e.Id = old.EventId
LEFT JOIN Athletes a ON a.Id = old.AthleteId
WHERE old.[Rank] IS NOT NULL AND old.Best = 1 AND old.FirstBest > 1
ORDER BY e.EventKey, old.[Rank];
GO
DECLARE @def NVARCHAR(MAX) = OBJECT_DEFINITION(OBJECT_ID('dbo.sp_RebuildLeaderboards'));
DECLARE @end NVARCHAR(50) = N') AS AthleteRank', @tie NVARCHAR(200) = N', (SELECT mt.[Date] FROM Meets mt WHERE mt.Id = p.MeetId), p.Id';
IF @def IS NULL
    RAISERROR('sp_RebuildLeaderboards not found', 16, 1);
ELSE IF CHARINDEX('FROM Meets mt WHERE', @def) = 0
BEGIN
    IF (LEN(@def) - LEN(REPLACE(@def, @end, N''))) / LEN(@end) <> 2 OR CHARINDEX('CREATE PROCEDURE', @def) = 0
        RAISERROR('sp_RebuildLeaderboards has an unexpected shape; add the tie-break to both AthleteRank orderings by hand (see docs/schema.sql)', 16, 1);
    ELSE
    BEGIN
        SET @def = REPLACE(@def, @end, @tie + @end);
        SET @def = STUFF(@def, CHARINDEX('CREATE PROCEDURE', @def), LEN('CREATE PROCEDURE'), 'ALTER PROCEDURE');
        EXEC (@def);
    END
END
GO
EXEC dbo.sp_RebuildLeaderboards;
GO
