-- athletic.net pages for the 2027 meets that were listed there on December 24, 2026, matched by name and date.
-- Safe to run twice: a meet that already has a link is left alone. Add the others in Admin (Official Results URL) as hosts post them.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @links TABLE (Name NVARCHAR(200), Date DATE, MeetId INT);
INSERT INTO @links VALUES
    ('2027 Kent State University - HS Meet #1', '2027-01-23', 673324),
    ('2027 Ashland HS Hi-Performance Meet', '2027-02-19', 673356),
    ('2027 Jim Hauser Pirate Relays', '2027-04-02', 679691),
    ('2027 Wooster HS/Nikki Reynolds Track & Field Invitational', '2027-05-01', 677230),
    ('2027 Fairless Twilight Invitational', '2027-05-07', 682769);

IF EXISTS (SELECT 1 FROM @links l WHERE (SELECT COUNT(*) FROM Meets m WHERE m.Name = l.Name AND CAST(m.Date AS DATE) = l.Date) <> 1)
    THROW 50021, 'A meet is missing or listed twice', 1;

UPDATE m SET OfficialResultsUrl = CONCAT('https://www.athletic.net/TrackAndField/meet/', l.MeetId)
FROM Meets m INNER JOIN @links l ON l.Name = m.Name
WHERE m.OfficialResultsUrl IS NULL;

COMMIT;
SELECT CONVERT(char(10), Date, 23) AS Date, Name, OfficialResultsUrl FROM Meets WHERE Date >= '2027-01-01' AND OfficialResultsUrl IS NOT NULL ORDER BY Date;
