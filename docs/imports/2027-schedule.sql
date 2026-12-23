-- The 2027 meet schedule, from the team's schedule sheet (December 2026). Safe to run twice: whatever is already there is skipped.
-- * The 2026-2027 season is added only if it is missing (it was already set up, and current, on the live database).
-- * Start times are from the sheet; midnight means none was given. Bus times are not stored.
-- * Names are athletic.net's (the OHSAA's official partner), December 2026: the 2027 listing, or the 2026 one where 2027 is not up yet.
-- * Two-day meets have a row per day. Results go on the last day, as in earlier seasons. The "Day 1" row is not counted as a meet.
-- * The Cloverleaf Youth Track Meet (April 29) and Prom Weekend are on the sheet but left out on purpose.
-- * District and Regional sites, and the divisions, are not known yet.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM Seasons WHERE Name = '2026-2027')
    INSERT INTO Seasons (Name, StartDate, EndDate, IsCurrentSeason, Status, ScoringEnabled) VALUES ('2026-2027', '2026-12-01', '2027-06-30', 0, 1, 1);
DECLARE @season INT = (SELECT Id FROM Seasons WHERE Name = '2026-2027');

IF NOT EXISTS (SELECT 1 FROM Locations WHERE Name = 'Cuyahoga Falls High School')
    INSERT INTO Locations (Name, City, State, ZipCode, Country) VALUES ('Cuyahoga Falls High School', 'Cuyahoga Falls', 'OH', '44221', 'USA');

INSERT INTO Schools (Name)
SELECT n.Name FROM (VALUES ('Tallmadge'), ('Kent Roosevelt'), ('Cuyahoga Falls')) n(Name)
WHERE NOT EXISTS (SELECT 1 FROM Schools s WHERE s.Name = n.Name AND s.Deleted = 0);

DECLARE @meets TABLE (Name NVARCHAR(200), Date DATETIME2, Location NVARCHAR(200), Environment SMALLINT, MeetType SMALLINT);
INSERT INTO @meets VALUES
    ('2027 Kent State University - HS Meet #1', '2027-01-23T10:00:00', 'Kent State University', 2, 3),
    ('2027 YSU HS Meet 3', '2027-02-06T00:00:00', 'Youngstown State University', 2, 3),
    ('2027 Cloverleaf Indoor Meet', '2027-02-16T15:00:00', 'Cloverleaf High School', 2, 3),
    ('2027 Ashland HS Hi-Performance Meet', '2027-02-19T00:00:00', 'Ashland University', 2, 3),
    ('2027 Univ. of Findlay Dave''s Running HS Last Chance - Saturday', '2027-02-20T00:00:00', 'University of Findlay', 2, 3),
    ('2027 OATCCC Indoor HS State Championship Meet', '2027-03-06T09:00:00', 'SPIRE Institute', 2, 3),
    ('2027 Cloverleaf Early Bird Relays', '2027-03-27T10:00:00', 'Cloverleaf High School', 1, 3),
    ('2027 Jim Hauser Pirate Relays', '2027-04-02T16:00:00', 'Perkins High School', 1, 3),
    ('2027 Norton-Tallmadge Double Dual', '2027-04-06T16:30:00', 'Cloverleaf High School', 1, 2),
    ('2027 Kent Roosevelt Dual', '2027-04-08T16:30:00', 'Cloverleaf High School', 1, 1),
    ('2027 Shelby HS Invitational', '2027-04-10T16:00:00', 'Shelby High School', 1, 3),
    ('2027 Woodridge-Streetsboro Double Dual', '2027-04-13T16:30:00', 'Woodridge High School', 1, 2),
    ('2027 Springfield-Field Double Dual', '2027-04-20T16:30:00', 'Field High School', 1, 2),
    ('2027 Keystone Track & Field Festival', '2027-04-23T16:00:00', 'Keystone High School', 1, 3),
    ('2027 Ravenna-Cuyahoga Falls Double Dual', '2027-04-27T16:30:00', 'Cuyahoga Falls High School', 1, 2),
    ('2027 Wooster HS/Nikki Reynolds Track & Field Invitational', '2027-05-01T09:00:00', 'Wooster High School', 1, 3),
    ('2027 New London Dual', '2027-05-05T16:15:00', 'Cloverleaf High School', 1, 1),
    ('2027 Fairless Twilight Invitational', '2027-05-07T16:00:00', 'Fairless High School', 1, 3),
    ('2027 Metro Athletic Conference Championship Day 1', '2027-05-13T16:00:00', 'Woodridge High School', 1, 3),
    ('2027 Metro Athletic Conference Championship', '2027-05-15T10:00:00', 'Woodridge High School', 1, 3),
    ('2027 District Track Meet Day 1', '2027-05-20T15:00:00', 'Unknown Location', 1, 3),
    ('2027 District Track Meet', '2027-05-22T10:00:00', 'Unknown Location', 1, 3),
    ('2027 Regional Track Meet Day 1', '2027-05-27T16:00:00', 'Unknown Location', 1, 3),
    ('2027 Regional Track Meet', '2027-05-29T10:00:00', 'Unknown Location', 1, 3),
    ('2027 OHSAA Jesse Owens Track & Field State Championships Day 1', '2027-06-05T00:00:00', 'Jesse Owens Memorial Stadium', 1, 3),
    ('2027 OHSAA Jesse Owens Track & Field State Championships', '2027-06-06T00:00:00', 'Jesse Owens Memorial Stadium', 1, 3);

IF EXISTS (SELECT 1 FROM @meets n WHERE (SELECT COUNT(*) FROM Locations l WHERE l.Name = n.Location) <> 1)
    THROW 50020, 'A location is missing or listed twice', 1;

DECLARE @added TABLE (Id INT, Name NVARCHAR(200));
INSERT INTO Meets (Name, Date, LocationId, Environment, HandTimed, SeasonId, EntryStatus, MeetLevel, MeetType, ScoringTemplateId)
OUTPUT inserted.Id, inserted.Name INTO @added
SELECT n.Name, n.Date, l.Id, n.Environment, 0, @season, 0, 1, n.MeetType, CASE WHEN n.Environment = 2 THEN NULL WHEN n.MeetType = 3 THEN 2 ELSE 1 END
FROM @meets n INNER JOIN Locations l ON l.Name = n.Location
WHERE NOT EXISTS (SELECT 1 FROM Meets m WHERE m.Name = n.Name)
ORDER BY n.Date;

DECLARE @opponents TABLE (Meet NVARCHAR(200), School NVARCHAR(200), SortOrder INT);
INSERT INTO @opponents VALUES
    ('2027 Norton-Tallmadge Double Dual', 'Norton', 0),
    ('2027 Norton-Tallmadge Double Dual', 'Tallmadge', 1),
    ('2027 Kent Roosevelt Dual', 'Kent Roosevelt', 0),
    ('2027 Woodridge-Streetsboro Double Dual', 'Woodridge', 0),
    ('2027 Woodridge-Streetsboro Double Dual', 'Streetsboro', 1),
    ('2027 Springfield-Field Double Dual', 'Springfield', 0),
    ('2027 Springfield-Field Double Dual', 'Field', 1),
    ('2027 Ravenna-Cuyahoga Falls Double Dual', 'Ravenna', 0),
    ('2027 Ravenna-Cuyahoga Falls Double Dual', 'Cuyahoga Falls', 1),
    ('2027 New London Dual', 'New London', 0);

IF EXISTS (SELECT 1 FROM @opponents o WHERE (SELECT COUNT(*) FROM Schools s WHERE s.Name = o.School AND s.Deleted = 0) <> 1)
    THROW 50021, 'A school is missing or listed twice', 1;

INSERT INTO MeetParticipants (MeetId, SchoolId, SortOrder)
SELECT a.Id, s.Id, o.SortOrder
FROM @added a INNER JOIN @opponents o ON o.Meet = a.Name INNER JOIN Schools s ON s.Name = o.School AND s.Deleted = 0;

SELECT (SELECT COUNT(*) FROM @added) AS MeetsAdded, (SELECT COUNT(*) FROM Meets WHERE SeasonId = @season) AS MeetsInSeason;
COMMIT TRANSACTION;
