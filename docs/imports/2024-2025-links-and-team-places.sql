-- Official results links and team places found on MileSplit and athletic.net for the 2024 and 2025 outdoor seasons.
-- Adds only what is missing, except the 2025 Metro link (see below). Safe to run twice.
-- Not on either site: the other nine duals of 2024 and 2025.
-- Left out: 2024 Division I Regional (the MileSplit sheet scores only some events), 2024 District (no scores posted),
-- 2024 State (big ties, ranks unclear), and meets where only one or two athletes went.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- 2025-05-05 Ravenna-Streetsboro Double Dual  <=  Streetsboro vs. Cloverleaf and Ravenna. Marks checked against ours.
UPDATE Meets SET OfficialResultsUrl = 'https://oh.milesplit.com/meets/663790' WHERE Id = 272 AND OfficialResultsUrl IS NULL;
-- 2025 Metro: Tony's link, which has the team scores. Was https://www.athletic.net/TrackAndField/meet/614395 (no scores there).
UPDATE Meets SET OfficialResultsUrl = 'https://oh.milesplit.com/meets/686244'
WHERE Id = 276 AND OfficialResultsUrl = 'https://www.athletic.net/TrackAndField/meet/614395';

DECLARE @places TABLE (MeetId INT, MeetDate DATE, Gender SMALLINT, Place INT, FieldSize INT, OurScore DECIMAL(7, 2));
INSERT INTO @places VALUES
    ( 37, '2024-03-23', 2,  1,  8, 103),   ( 37, '2024-03-23', 1,  1,  8, 82),    -- Early Bird Relays, milesplit 600237
    ( 64, '2024-04-13', 2,  3, 16,  72),   ( 64, '2024-04-13', 1,  2, 16, 83),    -- Cowen, athletic.net 554436 (boys tied for 2nd)
    ( 50, '2024-04-19', 2,  6, 10,  45.5), ( 50, '2024-04-19', 1,  7, 10, 49),    -- Green Twilight Relays, milesplit 584821
    (136, '2024-04-27', 2,  4, 12,  66),   (136, '2024-04-27', 1,  4, 13, 68),    -- Nikki Reynolds, milesplit 599694
    (258, '2025-03-29', 2,  2,  7,  83),   (258, '2025-03-29', 1,  5,  7, 54),    -- Early Bird Relays, milesplit 655975
    (147, '2025-04-19', 2,  1, 13, 116.5), (147, '2025-04-19', 1,  5, 12, 52),    -- Bay Rocket, milesplit 651785
    (247, '2025-04-26', 2,  3, 10,  75),   (247, '2025-04-26', 1,  4, 11, 44),    -- Green Twilight Relays, milesplit 652304
    (271, '2025-05-03', 2,  3, 15,  75),   (271, '2025-05-03', 1,  9, 14, 33),    -- Nikki Reynolds, milesplit 679505 (boys tied for 9th)
    (274, '2025-05-12', 1, 15, 17,   6),                                          -- Stars of Track and Field, milesplit 648529 (no girls scores posted)
    (269, '2025-05-24', 2,  2, 13, 128.5), (269, '2025-05-24', 1,  9, 17, 33),    -- Division II District, milesplit 679901
    (277, '2025-05-31', 2,  9, 36,  23),   (277, '2025-05-31', 1, 37, 40,  2);    -- Division II Regional, milesplit 680244 (girls tied for 9th)

IF EXISTS (SELECT 1 FROM @places v LEFT JOIN Meets m ON m.Id = v.MeetId AND CAST(m.Date AS date) = v.MeetDate WHERE m.Id IS NULL)
    THROW 50000, 'A meet id does not have the expected date. Nothing was saved.', 1;

INSERT INTO MeetTeamResults (MeetId, Gender, OurScore, Place, FieldSize)
SELECT v.MeetId, v.Gender, v.OurScore, v.Place, v.FieldSize
FROM @places v
WHERE NOT EXISTS (SELECT 1 FROM MeetTeamResults r WHERE r.MeetId = v.MeetId AND r.Gender = v.Gender AND r.Deleted = 0);

COMMIT;

SELECT m.Name, r.Gender, r.Place, r.FieldSize, r.OurScore
FROM MeetTeamResults r JOIN Meets m ON m.Id = r.MeetId JOIN @places v ON v.MeetId = r.MeetId AND v.Gender = r.Gender
WHERE r.Deleted = 0 ORDER BY m.Date, r.Gender;
SELECT Id, Name, OfficialResultsUrl FROM Meets WHERE Id IN (272, 276);
