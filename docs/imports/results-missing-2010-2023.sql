-- Results that are on the meet's own results page but were missing here (found December 27, 2026).
-- Only adds rows: an athlete who already has a result in that event at that meet is skipped. Safe to run twice.
-- The biggest gap was the 2013 Bob Knoll Invitational, where we had 15 of about 60 results.
-- Name spellings on the pages: Negal = Leah Nagel, Salomon = Alek Solomon, Andy = Andrew Jarrett, Zack = Zach Miglich, Vicky = Vickie Andrews.
-- Left out: relays without all four names, 2013 District boys 3200M (the page says "NO TIME"), athletes who are not on file,
-- and lines with only an entry mark and NH, ND, FOUL or NT (as before, those are treated as not recorded).
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @meets TABLE (Id INT, D DATE);
INSERT INTO @meets VALUES (69, '2013-05-11'), (118, '2012-05-16'), (180, '2013-04-27'), (207, '2010-03-27'), (239, '2022-05-12'), (314, '2017-05-05'), (320, '2019-05-06'), (57, '2023-05-11'), (317, '2019-04-06'), (315, '2017-05-05'), (190, '2006-05-13'), (244, '2011-04-16'), (65, '2008-04-19');
IF EXISTS (SELECT 1 FROM @meets v LEFT JOIN Meets m ON m.Id = v.Id AND CAST(m.Date AS date) = v.D WHERE m.Id IS NULL)
    THROW 50000, 'A meet id does not have the expected date. Nothing was saved.', 1;

DECLARE @r TABLE (MeetId INT, Gender SMALLINT, EventName NVARCHAR(100), First NVARCHAR(100), Last NVARCHAR(100), T FLOAT, D FLOAT);
INSERT INTO @r VALUES
    -- 2013 Bob Knoll Invitational: milesplit 145270
    (69, 2, '400M', 'Hannah', 'Swain', 65.36, NULL),
    (69, 2, '400M', 'Vanessa', 'Rivera', 69.9, NULL),
    (69, 1, '400M', 'Adam', 'Podolak', 54.19, NULL),
    (69, 1, '400M', 'Alek', 'Solomon', 65.59, NULL),
    (69, 2, '300M Hurdles', 'Sarah', 'Sommers', 56.06, NULL),
    (69, 2, '300M Hurdles', 'Kaylee', 'Gutschow', 58.31, NULL),
    (69, 2, '800M', 'Anna', 'Winnicki', 154.97, NULL),
    (69, 2, '800M', 'Leah', 'Nagel', 168.52, NULL),
    (69, 1, '800M', 'Chandler', 'Laux', 130.9, NULL),
    (69, 1, '800M', 'Eric', 'VanMeter', 140.57, NULL),
    (69, 2, '200M', 'Lauren', 'Frank', 29.21, NULL),
    (69, 2, '200M', 'Erian', 'Hamilton', 29.6, NULL),
    (69, 1, '200M', 'Adam', 'Podolak', 23.42, NULL),
    (69, 1, '200M', 'Ryan', 'Gall', 26.85, NULL),
    (69, 2, '3200M', 'Ashley', 'Murray', 687.22, NULL),
    (69, 1, '3200M', 'Andrew', 'Jarrett', 656.41, NULL),
    (69, 1, '3200M', 'Corey', 'Grabowski', 727.54, NULL),
    (69, 2, 'Discus', 'Angela', 'Landrum', NULL, 1109.0),
    (69, 2, 'Discus', 'Devanie', 'Baker', NULL, 991.0),
    (69, 1, 'Discus', 'Kyle', 'Arend', NULL, 1508.0),
    (69, 1, 'Discus', 'Tom', 'Wangler', NULL, 1246.0),
    (69, 2, 'High Jump', 'Vickie', 'Andrews', NULL, 58.0),
    (69, 2, 'High Jump', 'Emily', 'Meckley', NULL, 48.0),
    (69, 1, 'High Jump', 'Adam', 'Podolak', NULL, 70.0),
    (69, 2, 'Long Jump', 'Maddie', 'Brandt', NULL, 175.0),
    (69, 2, 'Long Jump', 'Kaylee', 'Gutschow', NULL, 166.0),
    (69, 1, 'Long Jump', 'Chandler', 'Laux', NULL, 236.75),
    (69, 1, 'Long Jump', 'Mark', 'Andrews', NULL, 177.0),
    (69, 2, 'Shot Put', 'Angela', 'Landrum', NULL, 390.0),
    (69, 2, 'Shot Put', 'Devanie', 'Baker', NULL, 330.0),
    (69, 1, 'Shot Put', 'Tom', 'Wangler', NULL, 530.0),
    (69, 1, 'Shot Put', 'Kyle', 'Arend', NULL, 415.5),
    (69, 2, 'Pole Vault', 'Natalie', 'Martz', NULL, 114.0),
    (69, 2, 'Pole Vault', 'Maddie', 'Brandt', NULL, 108.0),
    (69, 1, 'Pole Vault', 'Eddie', 'Andrews', NULL, 144.0),
    (69, 1, 'Pole Vault', 'Andrew', 'Jarrett', NULL, 120.0),
    (69, 2, 'Triple Jump', 'Kaylee', 'Gutschow', NULL, 347.75),
    (69, 2, 'Triple Jump', 'Anna', 'Winnicki', NULL, 314.75),
    (69, 1, 'Triple Jump', 'Chandler', 'Laux', NULL, 444.5),
    (69, 1, 'Triple Jump', 'Mark', 'Andrews', NULL, 379.0),
    -- 2012 Division I District Track Meet: milesplit 115003
    (118, 2, '3200M', 'Ashley', 'Murray', 722.62, NULL),
    (118, 2, 'Pole Vault', 'Natalie', 'Martz', NULL, 114.0),
    (118, 2, 'Pole Vault', 'Riley', 'Gresh', NULL, 90.0),
    (118, 2, 'Shot Put', 'Katie', 'Simpson', NULL, 362.75),
    (118, 1, 'Long Jump', 'Zach', 'Miglich', NULL, 256.0),
    (118, 1, 'Long Jump', 'Chandler', 'Laux', NULL, 217.75),
    (118, 1, 'Discus', 'Brian', 'Livingstone', NULL, 1712.0),
    (118, 1, 'Discus', 'Austin', 'Roberts', NULL, 1514.0),
    -- 2013 Amherst Comet Relays: milesplit 143459
    (180, 2, '3200M', 'Ashley', 'Murray', 664.98, NULL),
    -- 2010 Elk Relays: milesplit 67607 (each athlete's own throw or jump; they add up to the relay totals)
    (207, 2, 'Hammer Throw', 'Corrin', 'Early', NULL, 821.0),
    (207, 2, 'Hammer Throw', 'Tori', 'Gershom', NULL, 788.0),
    (207, 2, 'Hammer Throw', 'Katie', 'Simpson', NULL, 722.0),
    (207, 2, 'Pole Vault', 'Jennifer', 'Foster', NULL, 120.0),
    (207, 2, 'Pole Vault', 'Morgan', 'Eyring', NULL, 78.0),
    (207, 2, 'Discus', 'Katie', 'Simpson', NULL, 944.0),
    (207, 2, 'Discus', 'Tori', 'Gershom', NULL, 870.0),
    (207, 2, 'Discus', 'Corrin', 'Early', NULL, 795.0),
    (207, 2, 'Shot Put', 'Tori', 'Gershom', NULL, 361.0),
    (207, 2, 'Shot Put', 'Kari', 'Morris', NULL, 336.25),
    (207, 2, 'Shot Put', 'Corrin', 'Early', NULL, 334.25),
    (207, 2, 'Long Jump', 'Kelani', 'Nuckols', NULL, 184.25),
    (207, 2, 'Long Jump', 'Janelle', 'Shaffer', NULL, 180.0),
    (207, 2, 'Long Jump', 'Morgan', 'Eyring', NULL, 153.25),
    (207, 1, 'Hammer Throw', 'Steve', 'Dembowski', NULL, 1213.0),
    (207, 1, 'Hammer Throw', 'Cody', 'Furr', NULL, 1188.0),
    (207, 1, 'Hammer Throw', 'Brian', 'Livingstone', NULL, 1068.0),
    (207, 1, 'Pole Vault', 'Eddie', 'Andrews', NULL, 102.0),
    (207, 1, 'Triple Jump', 'Zach', 'Miglich', NULL, 446.5),
    (207, 1, 'Triple Jump', 'Will', 'Luppino', NULL, 406.25),
    (207, 1, 'Triple Jump', 'Jake', 'Sideris', NULL, 388.5),
    (207, 1, 'Long Jump', 'Zach', 'Miglich', NULL, 227.75),
    (207, 1, 'Long Jump', 'Joe', 'Hemperly', NULL, 222.0),
    (207, 1, 'Long Jump', 'Jesse', 'Agnes', NULL, 198.5),
    (207, 1, 'Shot Put', 'Cody', 'Furr', NULL, 550.25),
    (207, 1, 'Shot Put', 'Brian', 'Livingstone', NULL, 512.5),
    (207, 1, 'Shot Put', 'Austin', 'Roberts', NULL, 485.0),
    (207, 1, 'Discus', 'James', 'Crawford', NULL, 1455.0),
    (207, 1, 'Discus', 'Steve', 'Dembowski', NULL, 1410.0),
    (207, 1, 'Discus', 'Cody', 'Furr', NULL, 1339.0),
    (207, 1, 'High Jump', 'Jesse', 'Agnes', NULL, 63.0),
    (207, 1, 'High Jump', 'Kyle', 'Clemenz', NULL, 63.0),
    (207, 1, 'High Jump', 'Clay', 'Vondriska', NULL, 63.0),
    -- 2022 Metro Athletic Conference Championships: milesplit 465324
    (239, 1, 'Pole Vault', 'Dylan', 'Perman', NULL, 90.0),
    -- 2017 Dwight Schar Invitational: milesplit 280388
    (314, 1, '110M Hurdles', 'DeAnte', 'Taylor', 20.1, NULL),
    -- 2023 Metro Athletic Conference Championships: milesplit 542137
    (57, 2, 'Pole Vault', 'Payten', 'Shetterly', NULL, 73.0),
    -- 2019 New London Relays: milesplit 352490
    (317, 2, 'Shot Put', 'Maddie', 'Marshall', NULL, 268.0);

DECLARE @x TABLE (MeetId INT, EventId INT, AthleteId INT, T FLOAT, D FLOAT);
INSERT INTO @x
SELECT r.MeetId, e.Id, a.Id, r.T, r.D
FROM @r r
JOIN Events e ON e.Name = r.EventName AND e.Gender = r.Gender AND e.Environment = 1
JOIN Athletes a ON a.FirstName = r.First AND a.LastName = r.Last AND a.Gender = r.Gender;
IF (SELECT COUNT(*) FROM @x) <> 86 OR (SELECT COUNT(*) FROM (SELECT DISTINCT MeetId, EventId, AthleteId FROM @x) q) <> 86
    THROW 50001, 'An athlete or event was not found exactly once. Nothing was saved.', 1;

INSERT INTO Performances (AthleteId, MeetId, EventId, DistanceInches, TimeSeconds, SchoolRecord, SeasonBest, PersonalBest, ResultStatus)
SELECT x.AthleteId, x.MeetId, x.EventId, x.D, x.T, 0, 0, 0, 0
FROM @x x
WHERE NOT EXISTS (SELECT 1 FROM Performances p WHERE p.MeetId = x.MeetId AND p.EventId = x.EventId AND p.AthleteId = x.AthleteId);
SELECT @@ROWCOUNT AS IndividualResultsAdded;

-- 200M at Bob Knoll had prelims (round 1) and a final (round 3).
DECLARE @rounds TABLE (First NVARCHAR(100), Last NVARCHAR(100), Prelim FLOAT, Final FLOAT);
INSERT INTO @rounds VALUES ('Lauren', 'Frank', 29.21, 29.3), ('Erian', 'Hamilton', 29.6, 30.28), ('Adam', 'Podolak', 23.42, 23.66);
INSERT INTO PerformanceRounds (PerformanceId, Round, TimeSeconds)
SELECT p.Id, v.Round, v.T
FROM @rounds q
JOIN Athletes a ON a.FirstName = q.First AND a.LastName = q.Last
JOIN Performances p ON p.AthleteId = a.Id AND p.MeetId = 69
JOIN Events e ON e.Id = p.EventId AND e.Name = '200M'
CROSS APPLY (VALUES (1, q.Prelim), (3, q.Final)) v (Round, T)
WHERE NOT EXISTS (SELECT 1 FROM PerformanceRounds z WHERE z.PerformanceId = p.Id AND z.Round = v.Round);
SELECT @@ROWCOUNT AS RoundsAdded;

DECLARE @rel TABLE (K INT, MeetId INT, Gender SMALLINT, EventName NVARCHAR(100), T FLOAT, D FLOAT);
INSERT INTO @rel VALUES
    (1, 69, 2, '4x100M Relay', 56.23, NULL),
    (2, 69, 1, '4x100M Relay', 50.64, NULL),
    (3, 69, 2, '4x400M Relay', 263.32, NULL),
    (4, 69, 1, '4x400M Relay', 256.9, NULL),
    (5, 207, 1, '4x400M Steeple Relay', 275.4, NULL),
    (6, 207, 1, '3-Person Shot Put Relay', NULL, 1547.75),
    (7, 207, 1, '3-Person Discus Relay', NULL, 4204.0),
    (8, 207, 1, '3-Person Hammer Throw Relay', NULL, 3469.0),
    (9, 207, 1, '3-Person Triple Jump Relay', NULL, 1241.25),
    (10, 320, 2, '4x400M Relay', 293.19, NULL),
    (11, 315, 2, '4x200M Relay', 122.02, NULL);
DECLARE @legs TABLE (K INT, First NVARCHAR(100), Last NVARCHAR(100));
INSERT INTO @legs VALUES
    (1, 'Lauren', 'Frank'), (1, 'Erian', 'Hamilton'), (1, 'Megan', 'Brandt'), (1, 'Maddie', 'Brandt'),
    (2, 'Sean', 'Brown'), (2, 'Pablo', 'Gutierrez'), (2, 'James', 'Reinhart'), (2, 'Eddie', 'Andrews'),
    (3, 'Hannah', 'Swain'), (3, 'Erian', 'Hamilton'), (3, 'Lauren', 'Frank'), (3, 'Anna', 'Winnicki'),
    (4, 'Darren', 'Egner'), (4, 'Alek', 'Solomon'), (4, 'Jon', 'Cesare'), (4, 'Eric', 'VanMeter'),
    (5, 'Brandon', 'Boltz'), (5, 'Ryan', 'Weir'), (5, 'Bobby', 'Ellis'), (5, 'Chandler', 'Laux'),
    (6, 'Cody', 'Furr'), (6, 'Brian', 'Livingstone'), (6, 'Austin', 'Roberts'), (7, 'James', 'Crawford'),
    (7, 'Steve', 'Dembowski'), (7, 'Cody', 'Furr'), (8, 'Steve', 'Dembowski'), (8, 'Cody', 'Furr'),
    (8, 'Brian', 'Livingstone'), (9, 'Zach', 'Miglich'), (9, 'Will', 'Luppino'), (9, 'Jake', 'Sideris'),
    (10, 'Maria', 'Porras'), (10, 'Sophia', 'Spencer'), (10, 'Arabella', 'Polen'), (10, 'Makaela', 'Salyer'),
    (11, 'Sarasa', 'Sivapatham'), (11, 'Nyah', 'Hansen'), (11, 'Shae', 'Cornett'), (11, 'Kyra', 'Combs');
IF (SELECT COUNT(*) FROM @legs l JOIN @rel r ON r.K = l.K JOIN Athletes a ON a.FirstName = l.First AND a.LastName = l.Last AND a.Gender = r.Gender) <> 40
    THROW 50002, 'A relay runner was not found exactly once. Nothing was saved.', 1;

DECLARE @k INT = 1, @p INT, @e INT, @added INT = 0;
WHILE @k <= 11
BEGIN
    SET @e = NULL;
    SELECT @e = e.Id FROM @rel r JOIN Events e ON e.Name = r.EventName AND e.Gender = r.Gender AND e.Environment = 1 WHERE r.K = @k;
    IF @e IS NULL THROW 50003, 'A relay event was not found. Nothing was saved.', 1;
    IF NOT EXISTS (SELECT 1 FROM Performances p JOIN @rel r ON r.K = @k AND r.MeetId = p.MeetId WHERE p.EventId = @e AND p.AthleteId IS NULL)
    BEGIN
        INSERT INTO Performances (AthleteId, MeetId, EventId, DistanceInches, TimeSeconds, SchoolRecord, SeasonBest, PersonalBest, ResultStatus)
        SELECT NULL, MeetId, @e, D, T, 0, 0, 0, 0 FROM @rel WHERE K = @k;
        SET @p = SCOPE_IDENTITY();
        INSERT INTO PerformanceAthletes (PerformanceId, AthleteId)
        SELECT @p, a.Id FROM @legs l JOIN @rel r ON r.K = l.K JOIN Athletes a ON a.FirstName = l.First AND a.LastName = l.Last AND a.Gender = r.Gender WHERE l.K = @k;
        SET @added += 1;
    END
    SET @k += 1;
END
SELECT @added AS RelaysAdded;

-- Started but have no mark: 3 = did not finish, 4 = disqualified.
DECLARE @n TABLE (MeetId INT, Gender SMALLINT, EventName NVARCHAR(100), First NVARCHAR(100), Last NVARCHAR(100), S TINYINT);
INSERT INTO @n VALUES
    (207, 1, '2K Steeple Chase', 'Will', 'Luppino', 3),    -- milesplit 67607
    (190, 2, '200M', 'Caitlyn', 'Kilkenny', 3),            -- baumspage akronsuburban/res06
    (244, 2, '3200M', 'Tricia', 'Rice', 4),                -- milesplit 91883
    (65, 2, 'High Jump', 'Brittani', 'Pekar', 4);          -- milesplit 31453
IF (SELECT COUNT(*) FROM @n n JOIN Events e ON e.Name = n.EventName AND e.Gender = n.Gender AND e.Environment = 1
    JOIN Athletes a ON a.FirstName = n.First AND a.LastName = n.Last AND a.Gender = n.Gender) <> 4
    THROW 50004, 'An athlete without a mark was not found exactly once. Nothing was saved.', 1;
INSERT INTO Performances (AthleteId, MeetId, EventId, DistanceInches, TimeSeconds, SchoolRecord, SeasonBest, PersonalBest, ResultStatus)
SELECT a.Id, n.MeetId, e.Id, NULL, NULL, 0, 0, 0, n.S
FROM @n n JOIN Events e ON e.Name = n.EventName AND e.Gender = n.Gender AND e.Environment = 1
JOIN Athletes a ON a.FirstName = n.First AND a.LastName = n.Last AND a.Gender = n.Gender
WHERE NOT EXISTS (SELECT 1 FROM Performances p WHERE p.MeetId = n.MeetId AND p.EventId = e.Id AND p.AthleteId = a.Id);
SELECT @@ROWCOUNT AS NoMarkResultsAdded;

EXEC sp_RebuildLeaderboards;
COMMIT;

SELECT m.Id, m.Name, COUNT(*) AS Results
FROM Performances p JOIN Meets m ON m.Id = p.MeetId JOIN @meets v ON v.Id = m.Id
GROUP BY m.Id, m.Name ORDER BY m.Id;
