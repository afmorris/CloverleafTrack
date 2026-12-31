-- ============================================================
-- CloverleafTrack — Full Database Schema
-- SQL Server (T-SQL)
-- ============================================================
-- Enum reference (defined in CloverleafTrack.Models/Enums/):
--
--   EventType (SMALLINT):
--     0 = Field           individual field event (jumps, throws, pole vault)
--     1 = Running         individual running event
--     2 = FieldRelay      relay of a field event
--     3 = RunningRelay    relay of a running event (4x100, 4x400, etc.)
--     4 = JumpRelay       relay of a jump event
--     5 = ThrowsRelay     relay of a throws event
--
--   EventCategory (SMALLINT):
--     0 = Sprints
--     1 = Distance
--     2 = Throws
--     3 = Jumps
--     4 = Relays
--     5 = Hurdles
--
--   Environment (SMALLINT):
--     1 = Outdoor
--     2 = Indoor
--
--   Gender (SMALLINT):
--     1 = Male
--     2 = Female
--     3 = Mixed   (used for mixed-gender relay events)
--
--   MeetEntryStatus (INT stored in Meets.EntryStatus):
--     0 = NotAvailable
--     1 = Scanned
--     2 = Placeholder
--     3 = Entered
--
--   SeasonStatus (INT stored in Seasons.Status):
--     1 = Draft
--     2 = Importing
--     3 = Partial
--     4 = RecordOnly
--     5 = Complete
-- ============================================================


-- ============================================================
-- SEASONS
-- ============================================================
CREATE TABLE [dbo].[Seasons] (
    [Id]              INT            IDENTITY (1, 1) NOT NULL,
    [Name]            NVARCHAR (100) NOT NULL,
    [StartDate]       DATE           NULL,
    [EndDate]         DATE           NULL,
    [IsCurrentSeason] BIT            DEFAULT ((0)) NOT NULL,
    [Notes]           NVARCHAR (250) NULL,
    [Status]          INT            DEFAULT ((0)) NOT NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC)
);


-- ============================================================
-- LOCATIONS
-- ============================================================
CREATE TABLE [dbo].[Locations] (
    [Id]      INT            IDENTITY (1, 1) NOT NULL,
    [Name]    NVARCHAR (200) NOT NULL,
    [City]    NVARCHAR (100) NULL,
    [State]   NVARCHAR (50)  NULL,
    [ZipCode] NVARCHAR (20)  NULL,
    [Country] NVARCHAR (50)  DEFAULT ('USA') NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC)
);


-- ============================================================
-- MEETS
-- ============================================================
CREATE TABLE [dbo].[Meets] (
    [Id]          INT            IDENTITY (1, 1) NOT NULL,
    [Name]        NVARCHAR (200) NOT NULL,
    [Date]        DATETIME2 (3)  NOT NULL,
    [LocationId]  INT            NULL,
    [Environment] SMALLINT       NOT NULL,   -- See Environment enum above
    [HandTimed]   BIT            NOT NULL,
    [SeasonId]    INT            NOT NULL,
    [EntryStatus] INT            DEFAULT ((0)) NOT NULL,   -- See MeetEntryStatus enum above
    [EntryNotes]  NVARCHAR (MAX) NULL,
    [MeetLevel]   SMALLINT       DEFAULT ((1)) NOT NULL,   -- See MeetLevel enum: 1=Varsity, 2=JV
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Meets_Seasons]   FOREIGN KEY ([SeasonId])   REFERENCES [dbo].[Seasons]   ([Id]),
    CONSTRAINT [FK_Meets_Locations] FOREIGN KEY ([LocationId]) REFERENCES [dbo].[Locations] ([Id])
);

CREATE NONCLUSTERED INDEX [IX_Meets_SeasonId]
    ON [dbo].[Meets]([SeasonId] ASC);

CREATE NONCLUSTERED INDEX [IX_Meets_LocationId]
    ON [dbo].[Meets]([LocationId] ASC);


-- ============================================================
-- ATHLETES
-- ============================================================
CREATE TABLE [dbo].[Athletes] (
    [Id]             INT            IDENTITY (1, 1) NOT NULL,
    [FirstName]      NVARCHAR (100) NOT NULL,
    [LastName]       NVARCHAR (100) NOT NULL,
    [Gender]         SMALLINT       NOT NULL,   -- See Gender enum above
    [GraduationYear] INT            NOT NULL,
    [IsActive]       BIT            DEFAULT ((1)) NOT NULL,
    [GraduationYearIsEstimate] BIT  DEFAULT ((0)) NOT NULL,   -- the last season the athlete appears in (see migration_newspaper_meets.sql)
    PRIMARY KEY CLUSTERED ([Id] ASC)
);


-- ============================================================
-- EVENTS
-- Individual and relay event definitions.
-- NOTE: Mixed-gender running relay events are stored in a
--       separate RunningRelayEvents table (UNIQUEIDENTIFIER Id,
--       no EventKey column). See that table definition below.
-- ============================================================
CREATE TABLE [dbo].[Events] (
    [Id]                     INT            IDENTITY (1, 1) NOT NULL,
    [Name]                   NVARCHAR (150) NOT NULL,
    [EventKey]               NVARCHAR (50)  NOT NULL,
    [EventType]              SMALLINT       NOT NULL,   -- See EventType enum above
    [Gender]                 SMALLINT       NOT NULL,   -- See Gender enum above
    [Environment]            SMALLINT       NOT NULL,   -- See Environment enum above
    [AthleteCount]           INT            NOT NULL,   -- Number of athletes per relay leg (1 for individual)
    [SortOrder]              INT            NULL,
    [EventCategory]          SMALLINT       NULL,       -- See EventCategory enum above
    [EventCategorySortOrder] INT            NULL,
    -- A race in yards: never ranked, never a school record (docs/migration_yard_events.sql)
    [IsLegacy]               AS CAST(CASE WHEN ' ' + [Name] + ' ' LIKE '% Yard %' OR ' ' + [Name] + ' ' LIKE '% Yards %' OR ' ' + [Name] + ' ' LIKE '% Mile %' THEN 1 ELSE 0 END AS BIT) PERSISTED NOT NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_Events_EventKey_Gender_Environment]
        UNIQUE NONCLUSTERED ([EventKey] ASC, [Gender] ASC, [Environment] ASC)
);

CREATE UNIQUE NONCLUSTERED INDEX [UX_Events_EventKey]
    ON [dbo].[Events]([EventKey] ASC);

CREATE NONCLUSTERED INDEX [IX_Events_EventType]
    ON [dbo].[Events]([EventType] ASC);

CREATE NONCLUSTERED INDEX [IX_Events_EventCategory]
    ON [dbo].[Events]([EventCategory] ASC);


-- ============================================================
-- PERFORMANCES
-- Core results table.
-- AthleteId is NULL for relay performances (athletes are
-- linked via PerformanceAthletes junction table instead).
-- Exactly one of DistanceInches or TimeSeconds must be non-NULL
-- (enforced by check constraint).
-- PersonalBest, SeasonBest, and SchoolRecord flags are set by
-- sp_RebuildLeaderboards — do NOT rely on them for relay rows
-- (they are not set for relay performances by the stored proc).
-- ============================================================
CREATE TABLE [dbo].[Performances] (
    [Id]                INT        IDENTITY (1, 1) NOT NULL,
    [AthleteId]         INT        NULL,            -- NULL for relay performances
    [MeetId]            INT        NOT NULL,
    [EventId]           INT        NOT NULL,
    [DistanceInches]    FLOAT (53) NULL,            -- Field events (higher = better)
    [TimeSeconds]       FLOAT (53) NULL,            -- Running events (lower = better)
    [SortedAthleteHash] CHAR (64)  NULL,            -- Hash of sorted relay athlete IDs; nullable, no NOT NULL constraint
    [SchoolRecord]      BIT        DEFAULT ((0)) NOT NULL,
    [SeasonBest]        BIT        DEFAULT ((0)) NOT NULL,
    [PersonalBest]      BIT        DEFAULT ((0)) NOT NULL,
    [ResultStatus]      TINYINT    DEFAULT ((0)) NOT NULL,  -- 0 Mark, 1 NM, 2 NH, 3 DNF, 4 DQ, 5 not on file (see migration_performance_result_status.sql)
    [PRAtTime]          BIT        DEFAULT ((0)) NOT NULL,  -- beat all EARLIER marks by this athlete in this event (or debut); never reset by a later PR (see migration_record_history.sql)
    [PreviousBest]      FLOAT (53) NULL,                    -- athlete's best earlier mark when PRAtTime = 1 (NULL on a debut)
    [SRAtTime]          BIT        DEFAULT ((0)) NOT NULL,  -- beat all earlier marks by anyone in this event (relays included)
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Performances_Athletes] FOREIGN KEY ([AthleteId]) REFERENCES [dbo].[Athletes] ([Id]),
    CONSTRAINT [FK_Performances_Meets]    FOREIGN KEY ([MeetId])    REFERENCES [dbo].[Meets]    ([Id]),
    CONSTRAINT [FK_Performances_Events]   FOREIGN KEY ([EventId])   REFERENCES [dbo].[Events]   ([Id]),
    CONSTRAINT [CK_Performances_MarkOrStatus]
        CHECK (
            ([ResultStatus] = 0 AND (
                ([DistanceInches] IS NOT NULL AND [TimeSeconds] IS NULL)
                OR ([DistanceInches] IS NULL AND [TimeSeconds] IS NOT NULL)))
            OR ([ResultStatus] BETWEEN 1 AND 5 AND [DistanceInches] IS NULL AND [TimeSeconds] IS NULL)
        )
);

CREATE NONCLUSTERED INDEX [IX_Performances_AthleteId]
    ON [dbo].[Performances]([AthleteId] ASC);

CREATE NONCLUSTERED INDEX [IX_Performances_EventId]
    ON [dbo].[Performances]([EventId] ASC);

CREATE NONCLUSTERED INDEX [IX_Performances_SortedAthleteHash]
    ON [dbo].[Performances]([SortedAthleteHash] ASC);

CREATE NONCLUSTERED INDEX [IX_Performances_MeetId]
    ON [dbo].[Performances]([MeetId] ASC);

CREATE NONCLUSTERED INDEX [IX_Performances_RecordFlags]
    ON [dbo].[Performances]([EventId] ASC, [SchoolRecord] ASC, [PersonalBest] ASC, [SeasonBest] ASC);


-- ============================================================
-- PERFORMANCE ATHLETES
-- Junction table linking relay performances to their athletes.
-- A relay Performance row has AthleteId = NULL; all team
-- members are stored here instead.
-- ============================================================
CREATE TABLE [dbo].[PerformanceAthletes] (
    [Id]            INT IDENTITY (1, 1) NOT NULL,
    [PerformanceId] INT NOT NULL,
    [AthleteId]     INT NOT NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_PerformanceAthletes_Performances] FOREIGN KEY ([PerformanceId]) REFERENCES [dbo].[Performances] ([Id]),
    CONSTRAINT [FK_PerformanceAthletes_Athletes]     FOREIGN KEY ([AthleteId])     REFERENCES [dbo].[Athletes]    ([Id])
);

CREATE NONCLUSTERED INDEX [IX_PerformanceAthletes_PerformanceId]
    ON [dbo].[PerformanceAthletes]([PerformanceId] ASC);

CREATE NONCLUSTERED INDEX [IX_PerformanceAthletes_AthleteId]
    ON [dbo].[PerformanceAthletes]([AthleteId] ASC);


-- ============================================================
-- LEADERBOARDS
-- All-time top-10 rankings per event, rebuilt from scratch by
-- sp_RebuildLeaderboards after every performance change.
-- Rank = 1 is used by the application as the school record
-- proxy for relay performances (since SchoolRecord flag on
-- relay Performance rows is not reliably set).
-- ============================================================
CREATE TABLE [dbo].[Leaderboards] (
    [Id]            INT      IDENTITY (1, 1) NOT NULL,
    [EventId]       INT      NOT NULL,
    [SeasonId]      INT      NOT NULL,
    [Gender]        SMALLINT NOT NULL,
    [Environment]   SMALLINT NOT NULL,
    [PerformanceId] INT      NOT NULL,
    [Rank]          INT      NOT NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Leaderboards_Events]       FOREIGN KEY ([EventId])       REFERENCES [dbo].[Events]       ([Id]),
    CONSTRAINT [FK_Leaderboards_Seasons]      FOREIGN KEY ([SeasonId])      REFERENCES [dbo].[Seasons]      ([Id]),
    CONSTRAINT [FK_Leaderboards_Performances] FOREIGN KEY ([PerformanceId]) REFERENCES [dbo].[Performances] ([Id])
);


-- ============================================================
-- RUNNING RELAY EVENTS
-- Separate table for mixed-gender (and any other) running relay
-- event definitions that cannot use the auto-INT identity of
-- the main Events table.  Uses UNIQUEIDENTIFIER as PK.
-- Application repositories must have corresponding rows in
-- Events table for these events to surface in the app UI.
-- ============================================================
CREATE TABLE [dbo].[RunningRelayEvents] (
    [Id]          UNIQUEIDENTIFIER DEFAULT (NEWID()) NOT NULL,
    [Name]        NVARCHAR (150) NOT NULL,
    [Gender]      INT            NOT NULL,   -- See Gender enum above (stored as INT here)
    [SortOrder]   INT            NULL,
    [Environment] INT            NOT NULL,   -- See Environment enum above (stored as INT here)
    [Deleted]     BIT            DEFAULT ((0)) NOT NULL,
    [DateCreated] DATETIME2 (7)  DEFAULT (GETUTCDATE()) NOT NULL,
    [DateUpdated] DATETIME2 (7)  NULL,
    [DateDeleted] DATETIME2 (7)  NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC)
);


-- ============================================================
-- PERSONAL BEST HISTORY
-- Audit trail of when each athlete achieved a personal best
-- for each event. Not the same as the PersonalBest flag on
-- Performances (which marks the current best only).
-- ============================================================
CREATE TABLE [dbo].[PersonalBestHistory] (
    [Id]            INT           IDENTITY (1, 1) NOT NULL,
    [AthleteId]     INT           NOT NULL,
    [EventId]       INT           NOT NULL,
    [PerformanceId] INT           NOT NULL,
    [AchievedDate]  DATETIME2 (3) NOT NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_PersonalBestHistory_Athlete_Event_Performance]
        UNIQUE NONCLUSTERED ([AthleteId] ASC, [EventId] ASC, [PerformanceId] ASC),
    CONSTRAINT [FK_PersonalBestHistory_Athletes]     FOREIGN KEY ([AthleteId])     REFERENCES [dbo].[Athletes]    ([Id]),
    CONSTRAINT [FK_PersonalBestHistory_Events]       FOREIGN KEY ([EventId])       REFERENCES [dbo].[Events]      ([Id]),
    CONSTRAINT [FK_PersonalBestHistory_Performances] FOREIGN KEY ([PerformanceId]) REFERENCES [dbo].[Performances]([Id])
);


-- ============================================================
-- sp_RebuildLeaderboards
-- Called after every Performance insert, update, or delete.
-- Rebuilds the entire Leaderboards table from scratch.
-- Also resets and recalculates PersonalBest, SeasonBest, and
-- SchoolRecord flags on Performances.
-- NOTE: PersonalBest, SeasonBest, and SchoolRecord are only set
--       for individual performances (AthleteId IS NOT NULL).
--       Relay performances keep these flags at 0; the app uses
--       AllTimeRank = 1 from Leaderboards as the school record
--       proxy for relay rows.
--
-- Also rebuilds PerformancePercentiles (one row per performance,
-- individual AND relay — population is every Performance row
-- sharing an EventId) and EventStatistics (median/Q1/Q3/mark
-- count per EventId). See "SCHEMA ADDITIONS: Percentile
-- Foundation" near the end of this file for both tables' DDL
-- and BRAIN.md for the tie-handling rationale.
-- ============================================================
CREATE PROCEDURE [dbo].[sp_RebuildLeaderboards]
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRANSACTION;

    BEGIN TRY
        PRINT 'Starting Leaderboards rebuild...';
        PRINT 'Timestamp: ' + CONVERT(VARCHAR, GETDATE(), 120);

        -- Step 1: Clear existing leaderboards
        TRUNCATE TABLE Leaderboards;

        -- Step 2: Reset all PersonalBest and SeasonBest flags
        UPDATE Performances
        SET PersonalBest = 0, SeasonBest = 0;

        -- Step 3: PersonalBest for DISTANCE events (individual only — AthleteId IS NOT NULL)
        WITH BestDistancePerformances AS (
            SELECT
                p.Id AS PerformanceId,
                RANK() OVER (
                    PARTITION BY p.AthleteId, p.EventId
                    ORDER BY p.DistanceInches DESC
                ) AS PerformanceRank
            FROM Performances p
            INNER JOIN Events e ON e.Id = p.EventId
            WHERE e.EventType IN (0, 2, 4, 5)   -- Field, FieldRelay, JumpRelay, ThrowsRelay
              AND p.DistanceInches IS NOT NULL
              AND p.AthleteId IS NOT NULL
        )
        UPDATE p
        SET p.PersonalBest = 1
        FROM Performances p
        INNER JOIN BestDistancePerformances bdp ON bdp.PerformanceId = p.Id
        WHERE bdp.PerformanceRank = 1;

        -- Step 4: PersonalBest for TIME events (individual only)
        WITH BestTimePerformances AS (
            SELECT
                p.Id AS PerformanceId,
                RANK() OVER (
                    PARTITION BY p.AthleteId, p.EventId
                    ORDER BY p.TimeSeconds ASC
                ) AS PerformanceRank
            FROM Performances p
            INNER JOIN Events e ON e.Id = p.EventId
            WHERE e.EventType IN (1, 3)   -- Running, RunningRelay
              AND p.TimeSeconds IS NOT NULL
              AND p.AthleteId IS NOT NULL
        )
        UPDATE p
        SET p.PersonalBest = 1
        FROM Performances p
        INNER JOIN BestTimePerformances btp ON btp.PerformanceId = p.Id
        WHERE btp.PerformanceRank = 1;

        -- Step 5: SeasonBest for DISTANCE events (individual only)
        WITH SeasonBestDistancePerformances AS (
            SELECT
                p.Id AS PerformanceId,
                RANK() OVER (
                    PARTITION BY p.AthleteId, p.EventId, m.SeasonId
                    ORDER BY p.DistanceInches DESC
                ) AS PerformanceRank
            FROM Performances p
            INNER JOIN Events e ON e.Id = p.EventId
            INNER JOIN Meets m ON m.Id = p.MeetId
            WHERE e.EventType IN (0, 2, 4, 5)
              AND p.DistanceInches IS NOT NULL
              AND p.AthleteId IS NOT NULL
        )
        UPDATE p
        SET p.SeasonBest = 1
        FROM Performances p
        INNER JOIN SeasonBestDistancePerformances sbdp ON sbdp.PerformanceId = p.Id
        WHERE sbdp.PerformanceRank = 1;

        -- Step 6: SeasonBest for TIME events (individual only)
        WITH SeasonBestTimePerformances AS (
            SELECT
                p.Id AS PerformanceId,
                RANK() OVER (
                    PARTITION BY p.AthleteId, p.EventId, m.SeasonId
                    ORDER BY p.TimeSeconds ASC
                ) AS PerformanceRank
            FROM Performances p
            INNER JOIN Events e ON e.Id = p.EventId
            INNER JOIN Meets m ON m.Id = p.MeetId
            WHERE e.EventType IN (1, 3)
              AND p.TimeSeconds IS NOT NULL
              AND p.AthleteId IS NOT NULL
        )
        UPDATE p
        SET p.SeasonBest = 1
        FROM Performances p
        INNER JOIN SeasonBestTimePerformances sbtp ON sbtp.PerformanceId = p.Id
        WHERE sbtp.PerformanceRank = 1;

        -- Step 7: Reset SchoolRecord flag on all Performances
        UPDATE Performances SET SchoolRecord = 0;

        -- Step 8: Set SchoolRecord = 1 for individual performances ranked #1 all-time
        --         Relay performances keep SchoolRecord = 0; the app uses AllTimeRank = 1
        --         from Leaderboards as the school record proxy for relay rows instead.
        UPDATE p
        SET p.SchoolRecord = 1
        FROM Performances p
        INNER JOIN Leaderboards lb ON lb.PerformanceId = p.Id
        WHERE lb.Rank = 1
          AND p.AthleteId IS NOT NULL;

        -- Step 9: Top 10 for DISTANCE-based events (includes relay — no AthleteId filter here)
        WITH BestAthletePerformances AS (
            SELECT
                p.Id AS PerformanceId,
                p.EventId,
                ROW_NUMBER() OVER (
                    PARTITION BY p.EventId, COALESCE(p.AthleteId, -1)
                    ORDER BY p.DistanceInches DESC, (SELECT mt.[Date] FROM Meets mt WHERE mt.Id = p.MeetId), p.Id -- a tied best belongs to the first meet it was done at
                ) AS AthleteRank
            FROM Performances p
            INNER JOIN Events e ON e.Id = p.EventId
            WHERE e.EventType IN (0, 2, 4, 5)
              AND p.DistanceInches IS NOT NULL
        ),
        RankedDistancePerformances AS (
            SELECT
                e.Id AS EventId,
                s.Id AS SeasonId,
                e.Gender,
                e.Environment,
                p.Id AS PerformanceId,
                RANK() OVER (
                    PARTITION BY e.Id, e.Gender, e.Environment
                    ORDER BY p.DistanceInches DESC
                ) AS Rank
            FROM BestAthletePerformances bap
            INNER JOIN Performances p ON p.Id = bap.PerformanceId
            INNER JOIN Events e ON e.Id = p.EventId
            INNER JOIN Meets m ON m.Id = p.MeetId
            INNER JOIN Seasons s ON s.Id = m.SeasonId
            WHERE bap.AthleteRank = 1 AND e.IsLegacy = 0
        )
        INSERT INTO Leaderboards (EventId, SeasonId, Gender, Environment, PerformanceId, Rank)
        SELECT EventId, SeasonId, Gender, Environment, PerformanceId, Rank
        FROM RankedDistancePerformances
        WHERE Rank <= 10;

        -- Step 10: Top 10 for TIME-based events (includes relay — no AthleteId filter here)
        WITH BestAthletePerformances AS (
            SELECT
                p.Id AS PerformanceId,
                p.EventId,
                ROW_NUMBER() OVER (
                    PARTITION BY p.EventId, COALESCE(p.AthleteId, -1)
                    ORDER BY p.TimeSeconds ASC, (SELECT mt.[Date] FROM Meets mt WHERE mt.Id = p.MeetId), p.Id -- a tied best belongs to the first meet it was done at
                ) AS AthleteRank
            FROM Performances p
            INNER JOIN Events e ON e.Id = p.EventId
            WHERE e.EventType IN (1, 3)
              AND p.TimeSeconds IS NOT NULL
        ),
        RankedTimePerformances AS (
            SELECT
                e.Id AS EventId,
                s.Id AS SeasonId,
                e.Gender,
                e.Environment,
                p.Id AS PerformanceId,
                RANK() OVER (
                    PARTITION BY e.Id, e.Gender, e.Environment
                    ORDER BY p.TimeSeconds ASC
                ) AS Rank
            FROM BestAthletePerformances bap
            INNER JOIN Performances p ON p.Id = bap.PerformanceId
            INNER JOIN Events e ON e.Id = p.EventId
            INNER JOIN Meets m ON m.Id = p.MeetId
            INNER JOIN Seasons s ON s.Id = m.SeasonId
            WHERE bap.AthleteRank = 1 AND e.IsLegacy = 0
        )
        INSERT INTO Leaderboards (EventId, SeasonId, Gender, Environment, PerformanceId, Rank)
        SELECT EventId, SeasonId, Gender, Environment, PerformanceId, Rank
        FROM RankedTimePerformances
        WHERE Rank <= 10;

        -- Step 11: Rebuild PerformancePercentiles — one row per PERFORMANCE
        --          (not just top-10; this covers every mark ever recorded).
        --          Population = every Performance row sharing EventId, which
        --          already isolates gender/environment/relay-vs-individual
        --          because UQ_Events_EventKey_Gender_Environment guarantees
        --          one EventId == one comparable population.
        --
        --          percentile(P) = 100 * (marks strictly worse than P) / (total marks in event)
        --          rounded to nearest integer, clamped 1..100. A lone mark in
        --          an event has no one to be "worse than" (0/1 = 0%), which
        --          would look like a broken/undefined value in the UI, so it
        --          is special-cased to 100 (the mark that stands alone is
        --          definitionally the event's best-and-only record).
        --
        --          Tie handling: COUNT(*) OVER (... ORDER BY value RANGE
        --          BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW) is used
        --          instead of RANK()/DENSE_RANK(). RANGE (not ROWS) framing
        --          means every row that ties on the ORDER BY key resolves to
        --          the SAME cumulative count, so CountBetterOrEqual — and
        --          therefore the derived percentile — is identical for all
        --          tied performances. RANK() would have produced the same
        --          result here too, but COUNT()-with-RANGE keeps the "count
        --          of marks not better than P" semantics explicit rather
        --          than relying on a rank-to-percentile conversion.
        TRUNCATE TABLE PerformancePercentiles;

        WITH DistancePercentileStats AS (
            SELECT
                p.Id AS PerformanceId,
                COUNT(*) OVER (PARTITION BY p.EventId) AS TotalMarks,
                COUNT(*) OVER (
                    PARTITION BY p.EventId
                    ORDER BY p.DistanceInches DESC
                    RANGE BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW
                ) AS CountBetterOrEqual   -- marks with DistanceInches >= this mark's (ties included)
            FROM Performances p
            INNER JOIN Events e ON e.Id = p.EventId
            WHERE e.EventType IN (0, 2, 4, 5)   -- Field, FieldRelay, JumpRelay, ThrowsRelay
              AND p.DistanceInches IS NOT NULL
        ),
        TimePercentileStats AS (
            SELECT
                p.Id AS PerformanceId,
                COUNT(*) OVER (PARTITION BY p.EventId) AS TotalMarks,
                COUNT(*) OVER (
                    PARTITION BY p.EventId
                    ORDER BY p.TimeSeconds ASC
                    RANGE BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW
                ) AS CountBetterOrEqual   -- marks with TimeSeconds <= this mark's (ties included)
            FROM Performances p
            INNER JOIN Events e ON e.Id = p.EventId
            WHERE e.EventType IN (1, 3)   -- Running, RunningRelay
              AND p.TimeSeconds IS NOT NULL
        ),
        AllPercentileStats AS (
            SELECT PerformanceId, TotalMarks, CountBetterOrEqual FROM DistancePercentileStats
            UNION ALL
            SELECT PerformanceId, TotalMarks, CountBetterOrEqual FROM TimePercentileStats
        ),
        ComputedPercentiles AS (
            SELECT
                PerformanceId,
                CASE
                    WHEN TotalMarks = 1 THEN 100
                    ELSE CAST(ROUND(100.0 * (TotalMarks - CountBetterOrEqual) / TotalMarks, 0) AS INT)
                END AS RawPercentile
            FROM AllPercentileStats WHERE PerformanceId NOT IN (SELECT y.Id FROM Performances y INNER JOIN Events ye ON ye.Id = y.EventId WHERE ye.IsLegacy = 1)
        )
        INSERT INTO PerformancePercentiles (PerformanceId, Percentile)
        SELECT
            PerformanceId,
            CAST(
                CASE
                    WHEN RawPercentile < 1 THEN 1
                    WHEN RawPercentile > 100 THEN 100
                    ELSE RawPercentile
                END AS TINYINT
            ) AS Percentile
        FROM ComputedPercentiles;

        -- Step 12: Rebuild EventStatistics — one row per EventId with the
        --          median/Q1/Q3 raw value and total mark count. MedianValue,
        --          Q1Value, and Q3Value are NULL when the event has fewer
        --          than 10 marks (too small a sample for a meaningful
        --          reference band); EventMarkCount is always populated.
        --          PERCENTILE_CONT is the linear-interpolation method, so an
        --          even-count population's median is the average of the two
        --          middle values (standard definition).
        TRUNCATE TABLE EventStatistics;

        WITH DistanceEventStats AS (
            SELECT DISTINCT
                p.EventId,
                COUNT(*) OVER (PARTITION BY p.EventId) AS EventMarkCount,
                PERCENTILE_CONT(0.5)  WITHIN GROUP (ORDER BY p.DistanceInches) OVER (PARTITION BY p.EventId) AS MedianValue,
                PERCENTILE_CONT(0.25) WITHIN GROUP (ORDER BY p.DistanceInches) OVER (PARTITION BY p.EventId) AS Q1Value,
                PERCENTILE_CONT(0.75) WITHIN GROUP (ORDER BY p.DistanceInches) OVER (PARTITION BY p.EventId) AS Q3Value
            FROM Performances p
            INNER JOIN Events e ON e.Id = p.EventId
            WHERE e.EventType IN (0, 2, 4, 5)
              AND p.DistanceInches IS NOT NULL
        ),
        TimeEventStats AS (
            SELECT DISTINCT
                p.EventId,
                COUNT(*) OVER (PARTITION BY p.EventId) AS EventMarkCount,
                PERCENTILE_CONT(0.5)  WITHIN GROUP (ORDER BY p.TimeSeconds) OVER (PARTITION BY p.EventId) AS MedianValue,
                PERCENTILE_CONT(0.25) WITHIN GROUP (ORDER BY p.TimeSeconds) OVER (PARTITION BY p.EventId) AS Q1Value,
                PERCENTILE_CONT(0.75) WITHIN GROUP (ORDER BY p.TimeSeconds) OVER (PARTITION BY p.EventId) AS Q3Value
            FROM Performances p
            INNER JOIN Events e ON e.Id = p.EventId
            WHERE e.EventType IN (1, 3)
              AND p.TimeSeconds IS NOT NULL
        ),
        AllEventStats AS (
            SELECT * FROM DistanceEventStats
            UNION ALL
            SELECT * FROM TimeEventStats
        )
        INSERT INTO EventStatistics (EventId, MedianValue, Q1Value, Q3Value, EventMarkCount)
        SELECT
            EventId,
            CASE WHEN EventMarkCount >= 10 THEN MedianValue ELSE NULL END,
            CASE WHEN EventMarkCount >= 10 THEN Q1Value ELSE NULL END,
            CASE WHEN EventMarkCount >= 10 THEN Q3Value ELSE NULL END,
            EventMarkCount
        FROM AllEventStats;

        -- Step 13: PRAtTime / PreviousBest / SRAtTime (definition in migration_record_history.sql)
        EXEC dbo.sp_RebuildRecordHistory;

        COMMIT TRANSACTION;
        PRINT 'Leaderboards rebuild completed successfully.';

    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;

        DECLARE @ErrorMessage  NVARCHAR(4000) = ERROR_MESSAGE();
        DECLARE @ErrorSeverity INT            = ERROR_SEVERITY();
        DECLARE @ErrorState    INT            = ERROR_STATE();

        PRINT 'ERROR: ' + @ErrorMessage;
        RAISERROR(@ErrorMessage, @ErrorSeverity, @ErrorState);
    END CATCH;
END;


-- ============================================================
-- SCHEMA ADDITIONS — Meet Participants, Entries, Placings
--                    & Season Scoring
-- ============================================================

-- ── Enum additions ──────────────────────────────────────────
--
--   MeetType (SMALLINT stored in Meets.MeetType):
--     1 = Dual          two teams (us vs. one opponent)
--     2 = DoubleDual    three teams (us vs. two opponents,
--                       scored independently per opponent pair)
--     3 = Invitational  multi-team; template-based scoring
--
-- ────────────────────────────────────────────────────────────


-- ============================================================
-- ALTER TABLE: Seasons — add ScoringEnabled flag
-- ============================================================
ALTER TABLE [dbo].[Seasons]
    ADD [ScoringEnabled] BIT DEFAULT ((0)) NOT NULL;


-- ============================================================
-- ALTER TABLE: Meets — add MeetType and ScoringTemplateId
-- ============================================================
ALTER TABLE [dbo].[Meets]
    ADD [MeetType]          SMALLINT DEFAULT ((1)) NOT NULL,   -- See MeetType enum above
        [ScoringTemplateId] INT      NULL;


-- ============================================================
-- SCORING TEMPLATES
-- Configurable point-per-place templates for invitational
-- meets.  Built-in templates (IsBuiltIn = 1) cannot be deleted.
-- ============================================================
CREATE TABLE [dbo].[ScoringTemplates] (
    [Id]          INT            IDENTITY (1, 1) NOT NULL,
    [Name]        NVARCHAR (100) NOT NULL,
    [IsBuiltIn]   BIT            DEFAULT ((0)) NOT NULL,
    [DateCreated] DATETIME2 (7)  DEFAULT (GETUTCDATE()) NOT NULL,
    [DateUpdated] DATETIME2 (7)  NULL,
    [Deleted]     BIT            DEFAULT ((0)) NOT NULL,
    [DateDeleted] DATETIME2 (7)  NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC)
);

-- ── Seed data: built-in 5-3-1 Dual/Double Dual template ────
INSERT INTO [dbo].[ScoringTemplates] ([Name], [IsBuiltIn])
VALUES ('Dual Meet (5-3-1)', 1);


-- ============================================================
-- SCORING TEMPLATE PLACES
-- Each row defines how many points are awarded for finishing
-- in a given place within a template.
-- ============================================================
CREATE TABLE [dbo].[ScoringTemplatePlaces] (
    [Id]                 INT            IDENTITY (1, 1) NOT NULL,
    [ScoringTemplateId]  INT            NOT NULL,
    [Place]              INT            NOT NULL,
    [Points]             DECIMAL (10,2) NOT NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ScoringTemplatePlaces_ScoringTemplates]
        FOREIGN KEY ([ScoringTemplateId]) REFERENCES [dbo].[ScoringTemplates] ([Id]),
    CONSTRAINT [UQ_ScoringTemplatePlaces_Template_Place]
        UNIQUE NONCLUSTERED ([ScoringTemplateId] ASC, [Place] ASC)
);

CREATE NONCLUSTERED INDEX [IX_ScoringTemplatePlaces_ScoringTemplateId]
    ON [dbo].[ScoringTemplatePlaces]([ScoringTemplateId] ASC);

-- ── Seed data: 5-3-1 places ─────────────────────────────────
DECLARE @DualTemplateId INT = SCOPE_IDENTITY();   -- inserted above
INSERT INTO [dbo].[ScoringTemplatePlaces] ([ScoringTemplateId], [Place], [Points])
VALUES (@DualTemplateId, 1, 5),
       (@DualTemplateId, 2, 3),
       (@DualTemplateId, 3, 1);


-- ============================================================
-- SCHOOLS
-- Persistent list of opponent schools referenced by meets.
-- Cloverleaf is always implicit and never stored here.
-- Soft-deleted (Deleted + DateDeleted).
-- ============================================================
CREATE TABLE [dbo].[Schools] (
    [Id]          INT            IDENTITY (1, 1) NOT NULL,
    [Name]        NVARCHAR (200) NOT NULL,
    [ShortName]   NVARCHAR (50)  NULL,
    [DateCreated] DATETIME2 (7)  DEFAULT (GETUTCDATE()) NOT NULL,
    [DateUpdated] DATETIME2 (7)  NULL,
    [Deleted]     BIT            DEFAULT ((0)) NOT NULL,
    [DateDeleted] DATETIME2 (7)  NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC)
);


-- ============================================================
-- MEET PARTICIPANTS
-- The opposing schools in a meet.  References Schools table.
-- Gender is NULL for all-gender participation (default); may be
-- set to Male/Female for gender-specific invitational fields.
-- Soft-deleted (Deleted + DateDeleted).
-- ============================================================
CREATE TABLE [dbo].[MeetParticipants] (
    [Id]          INT            IDENTITY (1, 1) NOT NULL,
    [MeetId]      INT            NOT NULL,
    [SchoolId]    INT            NOT NULL,
    [Gender]      SMALLINT       NULL,   -- NULL = all genders; see Gender enum above
    [SortOrder]   INT            DEFAULT ((0)) NOT NULL,
    [DateCreated] DATETIME2 (7)  DEFAULT (GETUTCDATE()) NOT NULL,
    [DateUpdated] DATETIME2 (7)  NULL,
    [Deleted]     BIT            DEFAULT ((0)) NOT NULL,
    [DateDeleted] DATETIME2 (7)  NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_MeetParticipants_Meets]   FOREIGN KEY ([MeetId])   REFERENCES [dbo].[Meets]   ([Id]),
    CONSTRAINT [FK_MeetParticipants_Schools] FOREIGN KEY ([SchoolId]) REFERENCES [dbo].[Schools] ([Id])
);

CREATE NONCLUSTERED INDEX [IX_MeetParticipants_MeetId]
    ON [dbo].[MeetParticipants]([MeetId] ASC);


-- ============================================================
-- MEET TEAM RESULTS
-- One row per (meet × gender × opponent).
-- OpponentMeetParticipantId is NULL for invitational results
-- (no specific opponent — just an overall place/field size).
-- Dual/DoubleDual rows store OurScore/OpponentScore.
-- Invitational rows store Place/FieldSize.
-- Soft-deleted (Deleted + DateDeleted).
-- ============================================================
CREATE TABLE [dbo].[MeetTeamResults] (
    [Id]                        INT            IDENTITY (1, 1) NOT NULL,
    [MeetId]                    INT            NOT NULL,
    [Gender]                    SMALLINT       NOT NULL,   -- See Gender enum above (Male=1, Female=2)
    [OpponentMeetParticipantId] INT            NULL,       -- NULL for invitational results
    [OurScore]                  DECIMAL (8,2)  NULL,
    [OpponentScore]             DECIMAL (8,2)  NULL,
    [Place]                     INT            NULL,
    [FieldSize]                 INT            NULL,
    [DateCreated]               DATETIME2 (7)  DEFAULT (GETUTCDATE()) NOT NULL,
    [DateUpdated]               DATETIME2 (7)  NULL,
    [Deleted]                   BIT            DEFAULT ((0)) NOT NULL,
    [DateDeleted]               DATETIME2 (7)  NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_MeetTeamResults_Meets]
        FOREIGN KEY ([MeetId]) REFERENCES [dbo].[Meets] ([Id]),
    CONSTRAINT [FK_MeetTeamResults_MeetParticipants]
        FOREIGN KEY ([OpponentMeetParticipantId]) REFERENCES [dbo].[MeetParticipants] ([Id])
);

CREATE NONCLUSTERED INDEX [IX_MeetTeamResults_MeetId]
    ON [dbo].[MeetTeamResults]([MeetId] ASC);


-- ============================================================
-- MEET EVENT SCORING OVERRIDES
-- Per-event template override within a meet.  When present,
-- this template takes precedence over the meet-level default.
-- ============================================================
CREATE TABLE [dbo].[MeetEventScoringOverrides] (
    [Id]                 INT IDENTITY (1, 1) NOT NULL,
    [MeetId]             INT NOT NULL,
    [EventId]            INT NOT NULL,
    [ScoringTemplateId]  INT NOT NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_MeetEventScoringOverrides_Meets]
        FOREIGN KEY ([MeetId]) REFERENCES [dbo].[Meets] ([Id]),
    CONSTRAINT [FK_MeetEventScoringOverrides_Events]
        FOREIGN KEY ([EventId]) REFERENCES [dbo].[Events] ([Id]),
    CONSTRAINT [FK_MeetEventScoringOverrides_ScoringTemplates]
        FOREIGN KEY ([ScoringTemplateId]) REFERENCES [dbo].[ScoringTemplates] ([Id]),
    CONSTRAINT [UQ_MeetEventScoringOverrides_Meet_Event]
        UNIQUE NONCLUSTERED ([MeetId] ASC, [EventId] ASC)
);


-- ============================================================
-- MEET ENTRIES
-- Pre-meet registration of an athlete (or relay) for an event.
-- PerformanceId is NULL until the post-meet result is entered.
-- AthleteId is NULL for relay entries (members are stored in
-- MeetEntryAthletes below).
-- ============================================================
CREATE TABLE [dbo].[MeetEntries] (
    [Id]            INT           IDENTITY (1, 1) NOT NULL,
    [MeetId]        INT           NOT NULL,
    [EventId]       INT           NOT NULL,
    [AthleteId]     INT           NULL,            -- NULL for relay entries
    [PerformanceId] INT           NULL,            -- NULL until result is entered
    [DateCreated]   DATETIME2 (7) DEFAULT (GETUTCDATE()) NOT NULL,
    [DateUpdated]   DATETIME2 (7) NULL,
    [Deleted]       BIT           DEFAULT ((0)) NOT NULL,
    [DateDeleted]   DATETIME2 (7) NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_MeetEntries_Meets]        FOREIGN KEY ([MeetId])        REFERENCES [dbo].[Meets]        ([Id]),
    CONSTRAINT [FK_MeetEntries_Events]       FOREIGN KEY ([EventId])       REFERENCES [dbo].[Events]       ([Id]),
    CONSTRAINT [FK_MeetEntries_Athletes]     FOREIGN KEY ([AthleteId])     REFERENCES [dbo].[Athletes]     ([Id]),
    CONSTRAINT [FK_MeetEntries_Performances] FOREIGN KEY ([PerformanceId]) REFERENCES [dbo].[Performances] ([Id])
);

CREATE NONCLUSTERED INDEX [IX_MeetEntries_MeetId]
    ON [dbo].[MeetEntries]([MeetId] ASC);

CREATE NONCLUSTERED INDEX [IX_MeetEntries_EventId]
    ON [dbo].[MeetEntries]([EventId] ASC);

CREATE NONCLUSTERED INDEX [IX_MeetEntries_AthleteId]
    ON [dbo].[MeetEntries]([AthleteId] ASC);


-- ============================================================
-- MEET ENTRY ATHLETES
-- Junction table linking relay MeetEntries to their athletes.
-- ============================================================
CREATE TABLE [dbo].[MeetEntryAthletes] (
    [Id]           INT IDENTITY (1, 1) NOT NULL,
    [MeetEntryId]  INT NOT NULL,
    [AthleteId]    INT NOT NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_MeetEntryAthletes_MeetEntries] FOREIGN KEY ([MeetEntryId]) REFERENCES [dbo].[MeetEntries] ([Id]),
    CONSTRAINT [FK_MeetEntryAthletes_Athletes]    FOREIGN KEY ([AthleteId])   REFERENCES [dbo].[Athletes]    ([Id])
);

CREATE NONCLUSTERED INDEX [IX_MeetEntryAthletes_MeetEntryId]
    ON [dbo].[MeetEntryAthletes]([MeetEntryId] ASC);

CREATE NONCLUSTERED INDEX [IX_MeetEntryAthletes_AthleteId]
    ON [dbo].[MeetEntryAthletes]([AthleteId] ASC);


-- ============================================================
-- MEET PLACINGS
-- One row per (performance, opponent) pairing.
-- MeetParticipantId is NULL for invitational placings
-- (overall place, no specific opponent).
-- FullPoints  = relay members each get the full template points.
-- SplitPoints = template points divided by AthleteCount.
--
-- Uniqueness:
--   • Per-opponent placing  — unique on (PerformanceId, MeetParticipantId)
--     where MeetParticipantId IS NOT NULL
--   • Invitational placing  — unique on PerformanceId
--     where MeetParticipantId IS NULL
--   SQL Server NULL != NULL in unique indexes, so the two
--   filtered indexes below cover both cases correctly.
-- ============================================================
CREATE TABLE [dbo].[MeetPlacings] (
    [Id]                  INT            IDENTITY (1, 1) NOT NULL,
    [MeetId]              INT            NOT NULL,
    [PerformanceId]       INT            NOT NULL,
    [MeetParticipantId]   INT            NULL,   -- NULL for invitational
    [Place]               INT            NOT NULL,
    [FullPoints]          DECIMAL (10,2) NOT NULL DEFAULT ((0)),
    [SplitPoints]         DECIMAL (10,2) NOT NULL DEFAULT ((0)),
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_MeetPlacings_Meets]            FOREIGN KEY ([MeetId])            REFERENCES [dbo].[Meets]            ([Id]),
    CONSTRAINT [FK_MeetPlacings_Performances]     FOREIGN KEY ([PerformanceId])     REFERENCES [dbo].[Performances]     ([Id]),
    CONSTRAINT [FK_MeetPlacings_MeetParticipants] FOREIGN KEY ([MeetParticipantId]) REFERENCES [dbo].[MeetParticipants] ([Id])
);

-- One placing per performance vs. specific opponent
CREATE UNIQUE NONCLUSTERED INDEX [UX_MeetPlacings_Perf_Participant]
    ON [dbo].[MeetPlacings]([PerformanceId] ASC, [MeetParticipantId] ASC)
    WHERE [MeetParticipantId] IS NOT NULL;

-- One overall placing per performance (invitational)
CREATE UNIQUE NONCLUSTERED INDEX [UX_MeetPlacings_Perf_Overall]
    ON [dbo].[MeetPlacings]([PerformanceId] ASC)
    WHERE [MeetParticipantId] IS NULL;

CREATE NONCLUSTERED INDEX [IX_MeetPlacings_MeetId]
    ON [dbo].[MeetPlacings]([MeetId] ASC);

CREATE NONCLUSTERED INDEX [IX_MeetPlacings_PerformanceId]
    ON [dbo].[MeetPlacings]([PerformanceId] ASC);


-- ============================================================
-- FK: Meets → ScoringTemplates (added after both tables exist)
-- ============================================================
ALTER TABLE [dbo].[Meets]
    ADD CONSTRAINT [FK_Meets_ScoringTemplates]
        FOREIGN KEY ([ScoringTemplateId]) REFERENCES [dbo].[ScoringTemplates] ([Id]);


-- ============================================================
-- NOTE: Team score / placement data is now stored in the
-- MeetTeamResults table (see above), not on the Meets table.
-- The old BoysScore, BoysOpponentScore, GirlsScore,
-- GirlsOpponentScore, BoysPlace, GirlsPlace, and FieldSize
-- columns have been removed from Meets.
-- See docs/migration_schools.sql for the migration script.
-- ============================================================


-- ============================================================
-- SCHEMA ADDITIONS — Field-Event Attempt Series (Issue #12)
-- ============================================================
--
-- Field-event throws/jumps often have up to 6 attempts per
-- performance (fouls, passes, valid marks). Performances only
-- ever stored the single best mark. PerformanceAttempts adds
-- the full per-attempt series as OPTIONAL, ADDITIVE child data.
--
-- Performances.DistanceInches is untouched by this addition and
-- keeps meaning exactly what it always has — "the best mark" —
-- so every existing query, sp_RebuildLeaderboards, and the
-- Leaderboards table keep working unchanged whether or not a
-- given Performance has attempt rows. A Performance NEVER
-- requires PerformanceAttempts rows to exist; 45 years of
-- history with no series data is expected and must render
-- identically to a performance that simply hasn't had its
-- series recorded yet.
--
-- CK_PerformanceAttempts_Valid enforces the same
-- foul/pass-XOR-distance rule per attempt that
-- CK_Performances_DistanceOrTime enforces per performance:
-- an attempt is either a foul, a pass, or a valid distance —
-- never more than one of those, never none of them.
--
-- ON DELETE CASCADE means deleting a Performance row deletes
-- its PerformanceAttempts automatically at the FK level. The
-- application layer (AdminPerformanceRepository.DeleteAsync)
-- must NOT also manually delete PerformanceAttempts rows —
-- that would be redundant, not harmful, but the FK already
-- guarantees no orphaned attempt rows are possible.
-- ============================================================
CREATE TABLE [dbo].[PerformanceAttempts] (
    [Id]             INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [PerformanceId]  INT NOT NULL,
    [AttemptNumber]  TINYINT NOT NULL,      -- 1..6
    [DistanceInches] FLOAT(53) NULL,        -- NULL when foul or pass
    [IsFoul]         BIT NOT NULL DEFAULT 0,
    [IsPass]         BIT NOT NULL DEFAULT 0,
    CONSTRAINT [FK_PerformanceAttempts_Performances]
        FOREIGN KEY ([PerformanceId]) REFERENCES [dbo].[Performances]([Id]) ON DELETE CASCADE,
    CONSTRAINT [UQ_PerformanceAttempts_Performance_Attempt]
        UNIQUE ([PerformanceId], [AttemptNumber]),
    CONSTRAINT [CK_PerformanceAttempts_Valid]
        CHECK (([IsFoul] = 1 AND [DistanceInches] IS NULL)
            OR ([IsPass] = 1 AND [DistanceInches] IS NULL)
            OR ([IsFoul] = 0 AND [IsPass] = 0 AND [DistanceInches] IS NOT NULL))
);

CREATE NONCLUSTERED INDEX [IX_PerformanceAttempts_PerformanceId]
    ON [dbo].[PerformanceAttempts]([PerformanceId] ASC);


-- ============================================================
-- SCHEMA ADDITIONS: Percentile Foundation (+ Median/IQR)
-- ============================================================
-- Both tables are rebuilt in full (TRUNCATE + repopulate) by
-- sp_RebuildLeaderboards in the same transaction as Leaderboards,
-- PersonalBest, SeasonBest, and SchoolRecord — see Steps 11-12
-- in the procedure body above. See BRAIN.md for the full design
-- rationale, especially why percentile lives in its own table
-- instead of a new column on Leaderboards.
-- ============================================================

-- ============================================================
-- PERFORMANCE PERCENTILES
-- One row per Performance (individual AND relay — every mark
-- ever recorded, not just the top-10 rows that live in
-- Leaderboards). Percentile is 1-100, higher is better, scoped
-- strictly to PerformanceId's EventId. Deliberately NOT a column
-- on Leaderboards: Leaderboards is documented ("All-time top-10
-- rankings") and consumed elsewhere as a top-10-only table (see
-- e.g. GetTopPerformancePerEventAsync, various "Rank <= 10"
-- queries); widening it to one row per performance would change
-- its cardinality contract for every existing consumer. A
-- dedicated table keeps that contract intact and mirrors the
-- existing Leaderboards/EventStatistics pattern of derived,
-- rebuild-owned data living outside the raw Performances table.
-- ============================================================
CREATE TABLE [dbo].[PerformancePercentiles] (
    [PerformanceId] INT     NOT NULL,
    [Percentile]    TINYINT NOT NULL,   -- 1-100, higher is better
    PRIMARY KEY CLUSTERED ([PerformanceId] ASC),
    CONSTRAINT [FK_PerformancePercentiles_Performances]
        FOREIGN KEY ([PerformanceId]) REFERENCES [dbo].[Performances] ([Id])
);


-- ============================================================
-- EVENT STATISTICS
-- One row per EventId: median/Q1/Q3 raw value (TimeSeconds or
-- DistanceInches, matching whichever column the event uses) and
-- total mark count. MedianValue/Q1Value/Q3Value are NULL when
-- EventMarkCount < 10 — too small a sample for a statistically
-- meaningful reference band; the eventual UI suppresses the band
-- when null. EventMarkCount is always populated so the UI can
-- render e.g. "#9 of 604" without a second query.
--
-- Lives in its own table (not denormalized onto Events) because
-- Events is configuration data (name, type, gender, environment)
-- maintained by admins; these values are derived and rebuilt on
-- every performance write, matching the Leaderboards precedent.
-- ============================================================
CREATE TABLE [dbo].[EventStatistics] (
    [EventId]        INT        NOT NULL,
    [MedianValue]    FLOAT (53) NULL,
    [Q1Value]        FLOAT (53) NULL,
    [Q3Value]        FLOAT (53) NULL,
    [EventMarkCount] INT        NOT NULL,
    PRIMARY KEY CLUSTERED ([EventId] ASC),
    CONSTRAINT [FK_EventStatistics_Events]
        FOREIGN KEY ([EventId]) REFERENCES [dbo].[Events] ([Id])
);


-- ============================================================
-- SCHEMA ADDITIONS — AI Meet Summaries (see docs/migration_meet_summaries.sql)
-- ============================================================
CREATE TABLE [dbo].[MeetSummaries] (
    [Id]          INT            IDENTITY (1, 1) NOT NULL,
    [MeetId]      INT            NOT NULL,
    [SummaryText] NVARCHAR (MAX) NOT NULL,
    [InputHash]   VARCHAR (64)   NOT NULL,   -- SHA-256 hex of fact sheet + prompt version
    [Model]       VARCHAR (64)   NOT NULL,
    [Status]      SMALLINT       NOT NULL,   -- 1 = Draft, 2 = Approved (SummaryStatus enum)
    [GeneratedAt] DATETIME2 (7)  NOT NULL CONSTRAINT [DF_MeetSummaries_GeneratedAt] DEFAULT (GETUTCDATE()),
    [ReviewedAt]  DATETIME2 (7)  NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_MeetSummaries_Meets] FOREIGN KEY ([MeetId]) REFERENCES [dbo].[Meets] ([Id]),
    CONSTRAINT [UQ_MeetSummaries_MeetId] UNIQUE NONCLUSTERED ([MeetId])
);


-- ============================================================
-- SCHEMA ADDITIONS — AI Athlete Summaries (see docs/migration_athlete_summaries.sql)
-- ============================================================
CREATE TABLE [dbo].[AthleteSummaries] (
    [Id]          INT            IDENTITY (1, 1) NOT NULL,
    [AthleteId]   INT            NOT NULL,
    [SummaryText] NVARCHAR (MAX) NOT NULL,
    [InputHash]   VARCHAR (64)   NOT NULL,   -- SHA-256 hex of fact sheet + prompt version
    [Model]       VARCHAR (64)   NOT NULL,
    [Status]      SMALLINT       NOT NULL,   -- 1 = Draft, 2 = Approved (SummaryStatus enum)
    [GeneratedAt] DATETIME2 (7)  NOT NULL CONSTRAINT [DF_AthleteSummaries_GeneratedAt] DEFAULT (GETUTCDATE()),
    [ReviewedAt]  DATETIME2 (7)  NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_AthleteSummaries_Athletes] FOREIGN KEY ([AthleteId]) REFERENCES [dbo].[Athletes] ([Id]),
    CONSTRAINT [UQ_AthleteSummaries_AthleteId] UNIQUE NONCLUSTERED ([AthleteId])
);


-- ============================================================
-- SCHEMA ADDITIONS — Performance Rounds (Prelim / Semifinal / Final)
-- See docs/migration_performance_rounds.sql (idempotent, run before deploy).
-- One extra row per round for running/relay performances that went through
-- rounds. Performances.TimeSeconds remains the best (min) round mark.
-- Athletes who ran only one round have NO rounds rows.
-- ============================================================
CREATE TABLE [dbo].[PerformanceRounds] (
    [Id]            INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [PerformanceId] INT        NOT NULL,
    [Round]         TINYINT    NOT NULL,      -- 1 = Prelim, 2 = Semifinal, 3 = Final
    [TimeSeconds]   FLOAT(53)  NOT NULL,
    CONSTRAINT [FK_PerformanceRounds_Performances]
        FOREIGN KEY ([PerformanceId]) REFERENCES [dbo].[Performances]([Id]) ON DELETE CASCADE,
    CONSTRAINT [UQ_PerformanceRounds_Performance_Round] UNIQUE ([PerformanceId], [Round]),
    CONSTRAINT [CK_PerformanceRounds_Round] CHECK ([Round] BETWEEN 1 AND 3)
);


-- ============================================================
-- SCHEMA ADDITIONS — Performance Bars (high jump / pole vault ladder)
-- See docs/migration_performance_bars.sql (idempotent, run before deploy).
-- One row per bar height the athlete took. Performances.DistanceInches
-- remains the best cleared height (highest bar whose Outcome ends in 'O').
-- ============================================================
CREATE TABLE [dbo].[PerformanceBars] (
    [Id]            INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [PerformanceId] INT         NOT NULL,
    [HeightInches]  FLOAT(53)   NOT NULL,
    [Outcome]       VARCHAR(3)  NOT NULL,
    CONSTRAINT [FK_PerformanceBars_Performances]
        FOREIGN KEY ([PerformanceId]) REFERENCES [dbo].[Performances]([Id]) ON DELETE CASCADE,
    CONSTRAINT [UQ_PerformanceBars_Performance_Height] UNIQUE ([PerformanceId], [HeightInches]),
    CONSTRAINT [CK_PerformanceBars_Outcome] CHECK ([Outcome] IN ('O', 'XO', 'XXO', 'XXX', 'P', 'XP', 'XXP', 'X', 'XX'))
);


GO

-- ============================================================
-- SCHEMA ADDITIONS: PR / school record at the time (BRAIN.md [C118])
-- Called by sp_RebuildLeaderboards (Step 13). Columns are declared on Performances above.
-- ============================================================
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

-- ============================================================
-- SCHEMA ADDITIONS — AI Season Summaries (see docs/migration_season_summaries.sql)
-- ============================================================
CREATE TABLE [dbo].[SeasonSummaries] (
    [Id]          INT            IDENTITY (1, 1) NOT NULL,
    [SeasonId]    INT            NOT NULL,
    [SummaryText] NVARCHAR (MAX) NOT NULL,
    [InputHash]   VARCHAR (64)   NOT NULL,
    [Model]       VARCHAR (64)   NOT NULL,
    [Status]      SMALLINT       NOT NULL,   -- 1 = Draft, 2 = Approved (SummaryStatus enum)
    [GeneratedAt] DATETIME2 (7)  NOT NULL CONSTRAINT [DF_SeasonSummaries_GeneratedAt] DEFAULT (GETUTCDATE()),
    [ReviewedAt]  DATETIME2 (7)  NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_SeasonSummaries_Seasons] FOREIGN KEY ([SeasonId]) REFERENCES [dbo].[Seasons] ([Id]),
    CONSTRAINT [UQ_SeasonSummaries_SeasonId] UNIQUE NONCLUSTERED ([SeasonId])
);


-- ============================================================
-- MEET SOURCES (migration_newspaper_meets.sql)
-- Where a meet's results came from, shown on the meet page.
-- ============================================================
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
