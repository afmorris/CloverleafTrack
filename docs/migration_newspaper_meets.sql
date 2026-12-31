-- What old newspaper results need. Idempotent. Run it BEFORE deploying: the app reads all three.
--   1. Performances.ResultStatus 5, "not on file": the place is known but the paper printed no time or distance. Like the other no-mark
--      statuses both marks are NULL, so sp_RebuildLeaderboards already leaves these rows out.
--   2. Athletes.GraduationYearIsEstimate: the class year is the last season the athlete appears in, because no source gives it.
--   3. MeetSources: where a meet's results came from (a newspaper page, a results sheet), shown at the end of the meet page.
--   4. sp_RebuildRecordHistory credits no school record before the 1979 season. Only a few of those meets are on file, so the best mark
--      so far is not a record. It still counts as an earlier mark, so a later one has to beat it. All-time ranks are not affected.
SET QUOTED_IDENTIFIER ON; SET ANSI_NULLS ON; SET XACT_ABORT ON;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Performances_MarkOrStatus' AND definition LIKE '%(5)%')
BEGIN
    BEGIN TRANSACTION;
    IF OBJECT_ID('dbo.CK_Performances_MarkOrStatus', 'C') IS NOT NULL
        ALTER TABLE dbo.Performances DROP CONSTRAINT CK_Performances_MarkOrStatus;
    ALTER TABLE dbo.Performances WITH CHECK ADD CONSTRAINT CK_Performances_MarkOrStatus CHECK (
        (ResultStatus = 0 AND ((DistanceInches IS NOT NULL AND TimeSeconds IS NULL) OR (DistanceInches IS NULL AND TimeSeconds IS NOT NULL)))
        OR (ResultStatus BETWEEN 1 AND 5 AND DistanceInches IS NULL AND TimeSeconds IS NULL));
    COMMIT TRANSACTION;
END
GO
IF COL_LENGTH('dbo.Athletes', 'GraduationYearIsEstimate') IS NULL
    ALTER TABLE dbo.Athletes ADD GraduationYearIsEstimate BIT NOT NULL CONSTRAINT DF_Athletes_GraduationYearIsEstimate DEFAULT (0);
GO
IF OBJECT_ID('dbo.MeetSources', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MeetSources (
        Id          INT IDENTITY (1, 1) NOT NULL PRIMARY KEY,
        MeetId      INT            NOT NULL CONSTRAINT FK_MeetSources_Meets REFERENCES dbo.Meets (Id),
        SortOrder   INT            NOT NULL CONSTRAINT DF_MeetSources_SortOrder DEFAULT (0),
        Publication NVARCHAR (150) NOT NULL,   -- "The Lodi Advertiser"
        PublishedOn DATE           NULL,
        Page        NVARCHAR (20)  NULL,
        Headline    NVARCHAR (250) NULL,
        Covers      NVARCHAR (600) NULL,       -- in our own words: what was printed, what was not, what we left out
        Url         NVARCHAR (500) NULL,       -- the original page (http/https)
        HeldBy      NVARCHAR (150) NULL,       -- "Medina County District Library"
        ImagePath   NVARCHAR (250) NULL,       -- "/img/clippings/1974-buckeye.webp"; only when we may show it
        ImageWidth  INT            NULL,
        ImageHeight INT            NULL
    );
    CREATE INDEX IX_MeetSources_MeetId ON dbo.MeetSources (MeetId);
END
GO
CREATE OR ALTER PROCEDURE [dbo].[sp_RebuildRecordHistory]
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE Performances
    SET PRAtTime = 0, PreviousBest = NULL, SRAtTime = 0
    WHERE PRAtTime = 1 OR PreviousBest IS NOT NULL OR SRAtTime = 1;

    -- Score: higher is always better (field = inches, running = negated seconds), so one MAX() window covers both.
    -- Order: day, meet time, round the mark was run in (prelim before final; no round rows = final), then best mark first, then Id. The frame excludes the current row, so PrevScore = best mark strictly before it.
    WITH Marks AS (
        SELECT
            p.Id,
            p.AthleteId,
            p.EventId,
            CAST(m.Date AS DATE) AS MeetDay,
            m.Date AS MeetDate,
            COALESCE((SELECT TOP 1 r.[Round] FROM PerformanceRounds r WHERE r.PerformanceId = p.Id AND r.TimeSeconds = p.TimeSeconds ORDER BY r.[Round]), 3) AS RoundSeq,
            CAST(CASE WHEN e.EventType IN (0, 2, 4, 5) THEN 1 ELSE 0 END AS BIT) AS IsField,
            CASE WHEN e.EventType IN (0, 2, 4, 5) THEN p.DistanceInches ELSE -p.TimeSeconds END AS Score
        FROM Performances p
        INNER JOIN Events e ON e.Id = p.EventId
        INNER JOIN Meets m ON m.Id = p.MeetId
        WHERE p.ResultStatus = 0
          AND p.AthleteId IS NOT NULL
          AND (p.DistanceInches IS NOT NULL OR p.TimeSeconds IS NOT NULL)
    ),
    Prior AS (
        SELECT
            Id, Score, IsField,
            MAX(Score) OVER (
                PARTITION BY AthleteId, EventId
                ORDER BY MeetDay, MeetDate, RoundSeq, Score DESC, Id
                ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING
            ) AS PrevScore
        FROM Marks
    )
    UPDATE p
    SET p.PRAtTime = 1,
        p.PreviousBest = CASE WHEN pr.PrevScore IS NULL THEN NULL
                              WHEN pr.IsField = 1 THEN pr.PrevScore
                              ELSE -pr.PrevScore END
    FROM Performances p
    INNER JOIN Prior pr ON pr.Id = p.Id
    WHERE pr.PrevScore IS NULL OR pr.Score > pr.PrevScore;

    -- School record at the time: same idea over the whole event population (relay rows have AthleteId NULL and are included).
    -- The event's first mark has no PrevScore and IS flagged: per the database it was the school record when set.
    WITH EventMarks AS (
        SELECT
            p.Id,
            p.EventId,
            CAST(m.Date AS DATE) AS MeetDay,
            m.Date AS MeetDate,
            COALESCE((SELECT TOP 1 r.[Round] FROM PerformanceRounds r WHERE r.PerformanceId = p.Id AND r.TimeSeconds = p.TimeSeconds ORDER BY r.[Round]), 3) AS RoundSeq,
            CASE WHEN e.EventType IN (0, 2, 4, 5) THEN p.DistanceInches ELSE -p.TimeSeconds END AS Score
        FROM Performances p
        INNER JOIN Events e ON e.Id = p.EventId
        INNER JOIN Meets m ON m.Id = p.MeetId
        WHERE p.ResultStatus = 0
          AND (p.DistanceInches IS NOT NULL OR p.TimeSeconds IS NOT NULL)
    ),
    EventPrior AS (
        SELECT
            Id, Score,
            MAX(Score) OVER (
                PARTITION BY EventId
                ORDER BY MeetDay, MeetDate, RoundSeq, Score DESC, Id
                ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING
            ) AS PrevScore
        FROM EventMarks WHERE EventId NOT IN (SELECT Id FROM Events WHERE IsLegacy = 1)
    )
    UPDATE p
    SET p.SRAtTime = 1
    FROM Performances p
    INNER JOIN EventPrior ep ON ep.Id = p.Id
    INNER JOIN Meets m ON m.Id = p.MeetId
    WHERE (ep.PrevScore IS NULL OR ep.Score > ep.PrevScore)
      AND m.Date >= '1978-12-01'; -- before that too few meets are on file to say what the record was
END;
GO
EXEC dbo.sp_RebuildLeaderboards;
GO
-- Check: 1, 1, 0.
SELECT (SELECT COUNT(*) FROM sys.check_constraints WHERE name = 'CK_Performances_MarkOrStatus' AND definition LIKE '%(5)%') AS NewStatusShouldBe1,
       (SELECT COUNT(*) FROM sys.tables WHERE name = 'MeetSources') AS SourcesTableShouldBe1,
       (SELECT COUNT(*) FROM Performances p INNER JOIN Meets m ON m.Id = p.MeetId WHERE m.Date < '1978-12-01' AND p.SRAtTime = 1) AS EarlyRecordsShouldBe0;
GO
