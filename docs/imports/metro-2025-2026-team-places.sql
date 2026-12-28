-- Team places for the Metro Athletic Conference Championships, 2025 and 2026 (8 teams each). Safe to run twice.
-- 2025: "Varsity Team Scores" in the complete results, https://oh.milesplit.com/meets/686244-metro-athletic-conference-mac-championship-2025
-- 2026: https://www.athletic.net/TrackAndField/meet/637822/teamscores
SET XACT_ABORT ON;
BEGIN TRANSACTION;

INSERT INTO MeetTeamResults (MeetId, Gender, OurScore, Place, FieldSize)
SELECT m.Id, v.Gender, v.OurScore, v.Place, 8
FROM (VALUES
    (N'2025 Metro Athletic Conference Championships', '2025-05-17', 2, 150.5, 2),
    (N'2025 Metro Athletic Conference Championships', '2025-05-17', 1,  62.0, 5),
    (N'2026 Metro Athletic Conference Championships', '2026-05-16', 2, 119.5, 3),
    (N'2026 Metro Athletic Conference Championships', '2026-05-16', 1,  74.0, 4)
) v (MeetName, MeetDate, Gender, OurScore, Place)
JOIN Meets m ON m.Name = v.MeetName AND CAST(m.Date AS date) = v.MeetDate
WHERE NOT EXISTS (SELECT 1 FROM MeetTeamResults r WHERE r.MeetId = m.Id AND r.Gender = v.Gender AND r.Deleted = 0);

SELECT m.Name, r.Gender, r.Place, r.FieldSize, r.OurScore
FROM MeetTeamResults r JOIN Meets m ON m.Id = r.MeetId
WHERE m.Name IN (N'2025 Metro Athletic Conference Championships', N'2026 Metro Athletic Conference Championships') AND r.Deleted = 0
ORDER BY m.Name, r.Gender;

IF (SELECT COUNT(*) FROM MeetTeamResults r JOIN Meets m ON m.Id = r.MeetId
    WHERE m.Name IN (N'2025 Metro Athletic Conference Championships', N'2026 Metro Athletic Conference Championships') AND r.Deleted = 0) <> 4
    THROW 50000, 'Expected four team places. Nothing was saved.', 1;
COMMIT;
