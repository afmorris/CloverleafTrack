-- December 2026 audit, part B: everything that needs Tony's eye. READ-ONLY: this script changes nothing.
-- Each list says what was found in the saved result files, so only the open questions are left.
SET NOCOUNT ON;
DROP TABLE IF EXISTS #R;
SELECT p.Id AS PerformanceId, p.MeetId, m.Name AS Meet, CAST(m.[Date] AS date) AS MeetDate, e.Id AS EventId, e.EventKey, e.Name AS EventName, e.Gender, p.AthleteId,
       ROUND(COALESCE(p.TimeSeconds, p.DistanceInches), 2) AS Mark, p.ResultStatus, IIF(p.TimeSeconds IS NULL, 1, 0) AS IsField,
       COALESCE(a.FirstName + N' ' + a.LastName, team.Names) AS Who,
       (SELECT STRING_AGG(CAST(mp.Place AS VARCHAR(9)), ', ') FROM MeetPlacings mp WHERE mp.PerformanceId = p.Id) AS Places
INTO #R
FROM Performances p
INNER JOIN Meets m ON m.Id = p.MeetId
INNER JOIN Events e ON e.Id = p.EventId
LEFT JOIN Athletes a ON a.Id = p.AthleteId
OUTER APPLY (SELECT STRING_AGG(x.FirstName + N' ' + x.LastName, N' / ') WITHIN GROUP (ORDER BY x.LastName, x.FirstName) AS Names
             FROM PerformanceAthletes pa INNER JOIN Athletes x ON x.Id = pa.AthleteId WHERE pa.PerformanceId = p.Id) team;
DROP TABLE IF EXISTS #Legs;  -- one row per athlete per result, relays included
SELECT PerformanceId, AthleteId INTO #Legs FROM #R WHERE AthleteId IS NOT NULL
UNION ALL SELECT r.PerformanceId, pa.AthleteId FROM #R r INNER JOIN PerformanceAthletes pa ON pa.PerformanceId = r.PerformanceId WHERE r.AthleteId IS NULL;

-- B2. 2024 New London Dual, 4x400M relays of 7:17 to 8:03. These can't be 4x800Ms: the girls' 7:17 would beat the women's world record (7:50.17), and the
-- meet has its own 4x800M rows (girls 11:15.70, boys 9:33.30). Tony said on 2026-10-17 that times near 8:00 are real, from the fun "4x4" relays
-- at this meet. So nothing is moved here, and they count as personal records like any other mark (Tony, 2026-12-27).
SELECT 'B2' AS Item, PerformanceId, EventKey, Mark, Who, Places FROM #R WHERE Meet = N'2024 New London Dual' AND MeetDate = '2024-04-29' AND (EventName LIKE '4x400M%' OR EventName LIKE '4x800M%') ORDER BY EventKey, Mark;

-- B5. Athletes with a result after June 30 of their class year. No class year is changed; confirm each.
SELECT 'B5' AS Item, a.Id AS AthleteId, a.FirstName, a.LastName, a.GraduationYear, COUNT(*) AS ResultsAfter, MIN(r.MeetDate) AS FirstAfter, MAX(r.MeetDate) AS LastAfter,
       (SELECT MIN(r2.MeetDate) FROM #Legs l2 INNER JOIN #R r2 ON r2.PerformanceId = l2.PerformanceId WHERE l2.AthleteId = a.Id) AS FirstEver,
       YEAR(DATEADD(MONTH, 5, MAX(r.MeetDate))) AS ClassYearAtLeast
FROM #Legs l INNER JOIN #R r ON r.PerformanceId = l.PerformanceId INNER JOIN Athletes a ON a.Id = l.AthleteId
WHERE r.MeetDate > DATEFROMPARTS(a.GraduationYear, 6, 30)
GROUP BY a.Id, a.FirstName, a.LastName, a.GraduationYear ORDER BY a.GraduationYear, a.LastName, a.FirstName;

-- B6. Isaac Baltic (class of 2024) after 2024-06-30. Lincoln Baltic (class of 2028) ran at every one of these meets or that same spring, in the same events.
SELECT 'B6' AS Item, r.PerformanceId, r.Meet, r.MeetDate, r.EventKey, r.Mark, r.Who, r.Places,
       (SELECT COUNT(*) FROM #Legs l2 INNER JOIN #R r2 ON r2.PerformanceId = l2.PerformanceId INNER JOIN Athletes k ON k.Id = l2.AthleteId
        WHERE r2.MeetId = r.MeetId AND k.FirstName = N'Lincoln' AND k.LastName = N'Baltic') AS LincolnResultsAtMeet
FROM #Legs l INNER JOIN #R r ON r.PerformanceId = l.PerformanceId INNER JOIN Athletes a ON a.Id = l.AthleteId
WHERE a.FirstName = N'Isaac' AND a.LastName = N'Baltic' AND r.MeetDate > '2024-06-30' ORDER BY r.MeetDate;

-- B8. Implausible marks, with what the saved result files say.
SELECT 'B8' AS Item, r.PerformanceId, r.Meet, r.MeetDate, r.EventKey, r.Mark, r.Who, x.Finding
FROM (VALUES
    (N'1988 Midpark-Medina Triangular',            'BOYS_OUTDOOR_4X100M_RELAY',            58.2,   N'Same time as the girls. No file saved. The boys ran 49.10 there in 1989.'),
    (N'2021 April Fools Triangular',               'BOYS_OUTDOOR_400M',                    102.33, N'No file saved. He ran 58.43 three days later, so 1:02.33 is likely.'),
    (N'2019 Smithie Frosh-Soph Invitational',      'BOYS_OUTDOOR_SHOT_PUT',                0.25,   N'The published sheet really prints 0.25. He threw 27-08.50 that April. Consider no mark.'),
    (N'2019 Ravenna-Streetsboro Double Dual',      'GIRLS_OUTDOOR_100M',                   65.4,   N'Correct time, wrong event: Bridgette Donahue, seated. Fixed by audit-2026-1.'),
    (N'2019 Ravenna-Streetsboro Double Dual',      'GIRLS_OUTDOOR_SEATED_100M',            65.4,   N'Fixed by audit-2026-1.'),
    (N'2023 Cloverleaf Early Bird Relays',         'GIRLS_OUTDOOR_3P_HIGH_JUMP_RELAY',     102,    N'8-06.00 for three people. Perhaps only two heights were added.'),
    (N'2025 Cloverleaf Early Bird Relays',         'BOYS_OUTDOOR_3P_HIGH_JUMP_RELAY',      126,    N'10-06.00 for three people. Perhaps only two heights were added.'),
    (N'2015 Division I District Track Meet',       'GIRLS_OUTDOOR_100M',                   18.1,   N'No file saved. She ran 13.40 five days earlier, so 13.81 or an injury.'),
    (N'2023 Division I District Track Meet',       'BOYS_OUTDOOR_4X200M_RELAY',            95.28,  N'Official prelim is 1:35.29 and the final 1:35.88, so the best should be 1:35.29.')
) x (Meet, EventKey, Mark, Finding)
INNER JOIN #R r ON r.Meet = x.Meet AND r.EventKey = x.EventKey AND r.Mark = x.Mark
ORDER BY r.MeetDate;
-- Chase Young's 31.34 (2023 Nikki Reynolds 110M hurdles final) is what athletic.net has: 8th in the final after a 16.88 prelim. His mark is the 16.88.
SELECT 'B8 rounds' AS Item, r.PerformanceId, r.Meet, r.EventKey, r.Mark, r.Who, pr.Round, pr.TimeSeconds
FROM PerformanceRounds pr INNER JOIN #R r ON r.PerformanceId = pr.PerformanceId WHERE r.Who = N'Chase Young' AND r.Meet = N'2023 Nikki Reynolds Invitational' ORDER BY pr.Round;

-- B9. Left over: Brooklynn Crist at the 2019 Ravenna-Streetsboro dual. The sheet has her in the standing 1600M (7:18.33) and shot put (21-08.50).
-- There is no seated 1600M event, and 21-08.50 is well past her seated best, so these were not moved.
-- Bridgette Donahue's 2018 Nikki Reynolds seated 100M (48.91) is right without a PR: she ran 42.20 two days earlier (2018-04-26).
SELECT 'B9' AS Item, r.PerformanceId, r.Meet, r.MeetDate, r.EventKey, r.Mark, r.Who, r.Places FROM #R r
WHERE r.Meet = N'2019 Ravenna-Streetsboro Double Dual' AND r.Who = N'Brooklynn Crist'
   OR r.Who = N'Bridgette Donahue' AND r.EventName = 'Seated 100M' AND r.MeetDate BETWEEN '2018-04-01' AND '2018-05-01' ORDER BY r.MeetDate;

-- B10. A better mark with a worse overall place, same meet and event. Some are right: a runner who was faster in the prelim than in the final
-- keeps the final's place. Field events have no such excuse. Duals are in the next list.
SELECT 'B10' AS Item, b.Meet, b.MeetDate, b.EventKey, b.Who AS BetterMark, b.Mark, pb.Place AS ItsPlace, w.Who AS WorseMark, w.Mark AS WorseMarkValue, pw.Place AS WorseMarkPlace
FROM #R b
INNER JOIN #R w ON w.MeetId = b.MeetId AND w.EventId = b.EventId AND w.ResultStatus = 0 AND (b.IsField = 1 AND b.Mark > w.Mark OR b.IsField = 0 AND b.Mark < w.Mark)
INNER JOIN MeetPlacings pb ON pb.PerformanceId = b.PerformanceId AND pb.MeetParticipantId IS NULL
INNER JOIN MeetPlacings pw ON pw.PerformanceId = w.PerformanceId AND pw.MeetParticipantId IS NULL AND pw.Place < pb.Place
WHERE b.ResultStatus = 0 ORDER BY b.MeetDate, b.EventKey, pw.Place;
-- The same against one opponent. Rows for the 2019 Ravenna-Streetsboro dual disappear once audit-2026-2 has run.
SELECT 'B10 dual' AS Item, b.Meet, b.MeetDate, b.EventKey, s.Name AS Opponent, b.Who AS BetterMark, b.Mark, pb.Place AS ItsPlace, w.Who AS WorseMark, w.Mark AS WorseMarkValue, pw.Place AS WorseMarkPlace
FROM #R b
INNER JOIN #R w ON w.MeetId = b.MeetId AND w.EventId = b.EventId AND w.ResultStatus = 0 AND (b.IsField = 1 AND b.Mark > w.Mark OR b.IsField = 0 AND b.Mark < w.Mark)
INNER JOIN MeetPlacings pb ON pb.PerformanceId = b.PerformanceId
INNER JOIN MeetPlacings pw ON pw.PerformanceId = w.PerformanceId AND pw.MeetParticipantId = pb.MeetParticipantId AND pw.Place < pb.Place
INNER JOIN MeetParticipants t ON t.Id = pb.MeetParticipantId
INNER JOIN Schools s ON s.Id = t.SchoolId
WHERE b.ResultStatus = 0 AND b.Meet <> N'2019 Ravenna-Streetsboro Double Dual' ORDER BY b.MeetDate, b.EventKey, s.Name, pw.Place;

-- B11. Relay lineups. "M. Brandt" twice is two people, Maddie and Megan. "A. Massi" twice is fixed by audit-2026-1.
SELECT 'B11 lineup' AS Item, r.PerformanceId, r.Meet, r.MeetDate, r.EventKey, r.Mark, r.Who, e.AthleteCount AS LegsExpected, n.Legs AS LegsOnFile,
       CASE WHEN n.Legs > n.People THEN 'same person twice' WHEN n.WrongGender > 0 THEN 'athlete of the other gender' WHEN n.TooYoung > 0 THEN 'athlete too young or graduated' ELSE 'legs missing' END AS Problem
FROM #R r INNER JOIN Events e ON e.Id = r.EventId
INNER JOIN (SELECT r1.PerformanceId, COUNT(*) AS Legs, COUNT(DISTINCT a.Id) AS People, SUM(IIF(r1.Gender IN (1, 2) AND a.Gender <> r1.Gender, 1, 0)) AS WrongGender,
                   SUM(IIF(r1.MeetDate < DATEFROMPARTS(a.GraduationYear - 4, 7, 1) OR r1.MeetDate > DATEFROMPARTS(a.GraduationYear, 6, 30), 1, 0)) AS TooYoung
            FROM #R r1 INNER JOIN PerformanceAthletes pa ON pa.PerformanceId = r1.PerformanceId INNER JOIN Athletes a ON a.Id = pa.AthleteId
            WHERE r1.AthleteId IS NULL GROUP BY r1.PerformanceId) n ON n.PerformanceId = r.PerformanceId
WHERE (n.Legs > n.People OR n.WrongGender > 0 OR n.TooYoung > 0 OR n.Legs < e.AthleteCount) ORDER BY Problem, r.MeetDate;
-- Two relays in one event with the same four people. At the 2019 Ravenna-Streetsboro dual the B teams carry the A team's names.
SELECT 'B11 same team' AS Item, a.PerformanceId, b.PerformanceId AS OtherId, a.Meet, a.MeetDate, a.EventKey, a.Mark, b.Mark AS OtherMark, a.Who
FROM #R a INNER JOIN #R b ON b.MeetId = a.MeetId AND b.EventId = a.EventId AND b.Who = a.Who AND b.PerformanceId > a.PerformanceId WHERE a.AthleteId IS NULL ORDER BY a.MeetDate;

-- B12. Current school records on an "Unknown Meet" page (the date is a stand-in), so the real meets can be filled in.
SELECT 'B12' AS Item, r.PerformanceId, r.EventKey, r.Mark, r.Who, r.Meet, r.MeetDate FROM #R r INNER JOIN Leaderboards l ON l.PerformanceId = r.PerformanceId AND l.[Rank] = 1
WHERE r.Meet LIKE '%Unknown Meet%' ORDER BY r.MeetDate, r.EventKey;

-- B13. Names without their apostrophe, and two pairs who may each be one person.
SELECT 'B13' AS Item, a.Id AS AthleteId, a.FirstName, a.LastName, a.Gender, a.GraduationYear, COUNT(r.PerformanceId) AS Results, MIN(r.MeetDate) AS FirstResult, MAX(r.MeetDate) AS LastResult,
       (SELECT STRING_AGG(x.EventName, ', ') FROM (SELECT DISTINCT r2.EventName FROM #Legs l2 INNER JOIN #R r2 ON r2.PerformanceId = l2.PerformanceId WHERE l2.AthleteId = a.Id) x) AS Events
FROM Athletes a LEFT JOIN #Legs l ON l.AthleteId = a.Id LEFT JOIN #R r ON r.PerformanceId = l.PerformanceId
WHERE a.LastName IN (N'OShea', N'ORourke', N'O''Shea', N'O''Rourke', N'Morhoric', N'Mohoric', N'Stupica')
GROUP BY a.Id, a.FirstName, a.LastName, a.Gender, a.GraduationYear ORDER BY a.LastName, a.FirstName;
-- If they were ever at the same meet in the same event, or on the same relay, they are two people.
SELECT 'B13 together' AS Item, a.LastName + N' / ' + b.LastName AS Pair, a.FirstName AS A, ra.EventName AS AEvent, ra.Mark AS AMark, b.FirstName AS B, rb.EventName AS BEvent, rb.Mark AS BMark, ra.Meet, ra.MeetDate
FROM Athletes a INNER JOIN Athletes b ON a.FirstName = N'Jacob' AND a.LastName = N'Morhoric' AND b.FirstName = N'Jake' AND b.LastName = N'Mohoric'
                                      OR a.FirstName = N'Janet' AND a.LastName = N'Stupica' AND b.FirstName = N'Jenny' AND b.LastName = N'Stupica'
INNER JOIN #Legs la ON la.AthleteId = a.Id INNER JOIN #R ra ON ra.PerformanceId = la.PerformanceId
INNER JOIN #Legs lb ON lb.AthleteId = b.Id INNER JOIN #R rb ON rb.PerformanceId = lb.PerformanceId AND rb.MeetId = ra.MeetId AND rb.EventId = ra.EventId
ORDER BY ra.MeetDate, ra.EventName;
