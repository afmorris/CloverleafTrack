-- Races in yards (440 yards, mile, 120 yard high hurdles ...), run in Ohio until about 1980, as events of their own.
-- A time in yards keeps its printed value, is never ranked, and is never a school record. The site shows "about 53.8 for 400M"
-- beside it, worked out when the page is built (YardRaces.cs) and never stored.
--   1. Events.IsLegacy, worked out from the name, so an event added later on the admin page gets it too. YardRaces.IsYardRace is the same rule.
--   2. The events. Each copies its kind, category and place in the order from the metric event named beside it.
--   3. "180M Low Hurdles" (one mark, Scott Chrislip, 23.0, 1972 State, fifth) is renamed "180 Yard Low Hurdles", which is what the state
--      results say it was. Its EventKey, and so its address, stays. Old value: Name = '180M Low Hurdles'.
--   4. sp_RebuildLeaderboards and sp_RebuildRecordHistory leave these events out of ranks, percentiles and records.
-- Patches the live procedures, because docs/schema.sql is not one runnable script. Idempotent. Run it BEFORE deploying: the app reads IsLegacy.
SET QUOTED_IDENTIFIER ON; SET ANSI_NULLS ON; SET XACT_ABORT ON;
GO
-- Preview (read-only): the event that will be renamed, and its marks.
SELECT e.Id, e.EventKey, e.Name AS OldName, '180 Yard Low Hurdles' AS NewName, a.FirstName, a.LastName, p.TimeSeconds, m.Name AS Meet
FROM Events e
LEFT JOIN Performances p ON p.EventId = e.Id
LEFT JOIN Athletes a ON a.Id = p.AthleteId
LEFT JOIN Meets m ON m.Id = p.MeetId
WHERE e.EventKey = 'BOYS_OUTDOOR_180M_LOW_HURDLES';
GO
IF COL_LENGTH('dbo.Events', 'IsLegacy') IS NULL
    ALTER TABLE dbo.Events ADD IsLegacy AS CAST(CASE WHEN ' ' + Name + ' ' LIKE '% Yard %' OR ' ' + Name + ' ' LIKE '% Yards %' OR ' ' + Name + ' ' LIKE '% Mile %' THEN 1 ELSE 0 END AS BIT) PERSISTED NOT NULL;
GO
BEGIN TRANSACTION;
UPDATE Events SET Name = N'180 Yard Low Hurdles' WHERE EventKey = 'BOYS_OUTDOOR_180M_LOW_HURDLES' AND Name = N'180M Low Hurdles';

DECLARE @new TABLE (Gender SMALLINT, KeyEnd NVARCHAR(40), Name NVARCHAR(150), Metric NVARCHAR(150));
INSERT INTO @new VALUES
    (1, '100Y', N'100 Yards', N'100M'),                 (2, '100Y', N'100 Yards', N'100M'),
    (1, '220Y', N'220 Yards', N'200M'),                 (2, '220Y', N'220 Yards', N'200M'),
    (1, '440Y', N'440 Yards', N'400M'),                 (2, '440Y', N'440 Yards', N'400M'),
    (1, '880Y', N'880 Yards', N'800M'),                 (2, '880Y', N'880 Yards', N'800M'),
    (1, 'MILE', N'Mile', N'1600M'),                     (2, 'MILE', N'Mile', N'1600M'),
    (1, 'TWO_MILE', N'Two Mile', N'3200M'),             (2, 'TWO_MILE', N'Two Mile', N'3200M'),
    (1, '120Y_HIGH_HURDLES', N'120 Yard High Hurdles', N'110M Hurdles'),
    (1, '330Y_HURDLES', N'330 Yard Hurdles', N'300M Hurdles'),
    (2, '80Y_HURDLES', N'80 Yard Hurdles', N'100M Hurdles'),
    (1, '4X110Y_RELAY', N'4x110 Yard Relay', N'4x100M Relay'), (2, '4X110Y_RELAY', N'4x110 Yard Relay', N'4x100M Relay'),
    (1, '4X220Y_RELAY', N'4x220 Yard Relay', N'4x200M Relay'), (2, '4X220Y_RELAY', N'4x220 Yard Relay', N'4x200M Relay'),
    (1, '4X440Y_RELAY', N'4x440 Yard Relay', N'4x400M Relay'), (2, '4X440Y_RELAY', N'4x440 Yard Relay', N'4x400M Relay'),
    (1, '4X880Y_RELAY', N'4x880 Yard Relay', N'4x800M Relay'),
    (2, '880Y_MEDLEY', N'880 Yard Medley Relay', N'800M Sprint Medley');

IF EXISTS (SELECT 1 FROM @new n WHERE (SELECT COUNT(*) FROM Events e WHERE e.Name = n.Metric AND e.Gender = n.Gender AND e.Environment = 1) <> 1)
BEGIN
    SELECT n.Gender, n.Metric AS MetricEventNotFoundOnce FROM @new n WHERE (SELECT COUNT(*) FROM Events e WHERE e.Name = n.Metric AND e.Gender = n.Gender AND e.Environment = 1) <> 1;
    THROW 50020, 'A metric event to copy from is missing or there twice; nothing was added', 1;
END

INSERT INTO Events (Name, EventKey, EventType, Gender, Environment, AthleteCount, SortOrder, EventCategory, EventCategorySortOrder)
SELECT n.Name, CONCAT(CASE n.Gender WHEN 1 THEN 'BOYS' ELSE 'GIRLS' END, '_OUTDOOR_', n.KeyEnd), e.EventType, e.Gender, e.Environment, e.AthleteCount, e.SortOrder, e.EventCategory, e.EventCategorySortOrder
FROM @new n
INNER JOIN Events e ON e.Name = n.Metric AND e.Gender = n.Gender AND e.Environment = 1
WHERE NOT EXISTS (SELECT 1 FROM Events x WHERE x.EventKey = CONCAT(CASE n.Gender WHEN 1 THEN 'BOYS' ELSE 'GIRLS' END, '_OUTDOOR_', n.KeyEnd));
COMMIT TRANSACTION;
GO
DECLARE @def NVARCHAR(MAX) = OBJECT_DEFINITION(OBJECT_ID('dbo.sp_RebuildLeaderboards'));
DECLARE @rank NVARCHAR(50) = N'WHERE bap.AthleteRank = 1', @pct NVARCHAR(50) = N'FROM AllPercentileStats';
IF @def IS NULL
    THROW 50021, 'sp_RebuildLeaderboards not found', 1;
IF CHARINDEX('IsLegacy', @def) = 0
BEGIN
    IF (LEN(@def) - LEN(REPLACE(@def, @rank, N''))) / LEN(@rank) <> 2 OR (LEN(@def) - LEN(REPLACE(@def, @pct, N''))) / LEN(@pct) <> 1 OR CHARINDEX('CREATE PROCEDURE', @def) = 0
        THROW 50022, 'sp_RebuildLeaderboards has an unexpected shape; add the IsLegacy conditions by hand (see docs/schema.sql)', 1;
    SET @def = REPLACE(@def, @rank, @rank + N' AND e.IsLegacy = 0');
    SET @def = REPLACE(@def, @pct, @pct + N' WHERE PerformanceId NOT IN (SELECT y.Id FROM Performances y INNER JOIN Events ye ON ye.Id = y.EventId WHERE ye.IsLegacy = 1)');
    SET @def = STUFF(@def, CHARINDEX('CREATE PROCEDURE', @def), LEN('CREATE PROCEDURE'), 'ALTER PROCEDURE');
    EXEC (@def);
END
GO
DECLARE @def NVARCHAR(MAX) = OBJECT_DEFINITION(OBJECT_ID('dbo.sp_RebuildRecordHistory')), @marks NVARCHAR(50) = N'FROM EventMarks';
DECLARE @create INT = CHARINDEX('CREATE', @def), @proc INT = CHARINDEX('PROCEDURE', @def);
IF @def IS NULL
    THROW 50023, 'sp_RebuildRecordHistory not found', 1;
IF CHARINDEX('IsLegacy', @def) = 0
BEGIN
    -- "CREATE OR ALTER" is kept as CREATE, some spaces, PROCEDURE.
    IF (LEN(@def) - LEN(REPLACE(@def, @marks, N''))) / LEN(@marks) <> 1 OR @create = 0 OR @proc - @create NOT BETWEEN 7 AND 20
        THROW 50024, 'sp_RebuildRecordHistory has an unexpected shape; add the IsLegacy condition by hand (see docs/schema.sql)', 1;
    SET @def = STUFF(@def, @create, @proc - @create, 'ALTER ');
    SET @def = REPLACE(@def, @marks, @marks + N' WHERE EventId NOT IN (SELECT Id FROM Events WHERE IsLegacy = 1)');
    EXEC (@def);
END
GO
EXEC dbo.sp_RebuildLeaderboards;
GO
-- Check: 24 events in yards, and no rank, percentile or record among them.
SELECT COUNT(*) AS YardEvents,
       (SELECT COUNT(*) FROM Leaderboards lb INNER JOIN Events e ON e.Id = lb.EventId WHERE e.IsLegacy = 1) AS RanksShouldBe0,
       (SELECT COUNT(*) FROM PerformancePercentiles pp INNER JOIN Performances p ON p.Id = pp.PerformanceId INNER JOIN Events e ON e.Id = p.EventId WHERE e.IsLegacy = 1) AS PercentilesShouldBe0,
       (SELECT COUNT(*) FROM Performances p INNER JOIN Events e ON e.Id = p.EventId WHERE e.IsLegacy = 1 AND p.SRAtTime = 1) AS RecordsShouldBe0
FROM Events WHERE IsLegacy = 1;
