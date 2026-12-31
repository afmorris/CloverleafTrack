"""Turns a file of newspaper results (docs/imports/newspapers/*.txt, format at the top of the first one) into a SQL script next to it.
    python scripts/newspaper-sql.py docs/imports/newspapers/1970-1977.txt
The script can be run again: it adds what isn't there yet, and lists results on the site that differ from the file without changing them. Run it with scripts/run-prod-sql.ps1."""
import re
import sys
from datetime import date
from pathlib import Path

VIEWER = 'https://mcdl.historyarchives.online/viewer?i=f&d={0}-{0}&k=cloverleaf%20track&m=between&ord=k1&fn={1}&df=1&dt=1&cid=2992'
CLIPPINGS = Path(__file__).parent.parent / 'CloverleafTrack.Web/wwwroot/img/clippings'
HELD_BY = 'Medina County District Library'
GENDER = {'boys': 1, 'girls': 2}


def q(value):
    if value is None or value == '':
        return 'NULL'
    return str(value) if isinstance(value, (int, float)) else "N'" + str(value).replace("'", "''") + "'"


def clipping(name):
    """(address on the site, width, height) of a clipping, read from the start of the WebP file."""
    if not name:
        return None, None, None
    head = (CLIPPINGS / f'{name}.webp').read_bytes()[:30]
    if head[8:15] == b'WEBPVP8' and head[15:16] == b' ':
        size = [int.from_bytes(head[i:i + 2], 'little') & 0x3FFF for i in (26, 28)]
    elif head[8:16] == b'WEBPVP8L':
        bits = int.from_bytes(head[21:25], 'little')
        size = [(bits & 0x3FFF) + 1, (bits >> 14 & 0x3FFF) + 1]
    else:
        raise ValueError(f'{name}.webp is not a plain WebP file')
    return f'/img/clippings/{name}.webp', *size


def mark(text, event):
    """(seconds, inches). 46-1.5 is feet and inches; 4:38.0 and 10.5 are times."""
    if text is None:
        return None, None
    feet = re.fullmatch(r'(\d+)-(\d+(?:\.\d+)?)', text)
    if feet:
        if float(feet[2]) >= 12:
            raise ValueError(f'{event}: {text}')
        return None, int(feet[1]) * 12 + float(feet[2])
    clock = re.fullmatch(r'(?:(\d+):)?(\d+\.\d+)', text)
    if not clock:
        raise ValueError(f'{event}: {text}')
    return round(int(clock[1] or 0) * 60 + float(clock[2]), 2), None


def read(path):
    athletes, meets, meet = {}, [], None
    for number, line in enumerate(path.read_text(encoding='utf-8').splitlines(), 1):
        text = line.strip()
        if not text or text.startswith('#'):
            continue
        try:
            if text.startswith('athlete '):
                key, rest = text[8:].split(' = ')
                name, gender, year, *on_file = [p.strip() for p in rest.split(',')]
                first, last = name.split(' ', 1)
                if key in athletes:
                    raise ValueError('listed twice')
                athletes[key] = (first, last, GENDER[gender], int(year), bool(on_file))
            elif text.startswith('meet '):
                name, day, kind, place, *indoor = [p.strip() for p in text[5:].split('|')]
                if indoor not in ([], ['indoor']):
                    raise ValueError(indoor)
                meet = dict(name=name, date=date.fromisoformat(day), opponent=kind[5:] if kind.startswith('dual ') else None,
                            place=place, indoor=bool(indoor), scores=[], sources=[], covers=None, results=[])
                meets.append(meet)
            elif text.startswith('score '):
                m = re.fullmatch(r'score (boys|girls)(?: ([\d.]+)(?:-([\d.]+))?)?(?: place (\d+)(?: of (\d+))?)?', text)
                meet['scores'].append((GENDER[m[1]], *(float(x) if x else None for x in m.group(2, 3)), *(int(x) if x else None for x in m.group(4, 5))))
            elif text.startswith('source '):
                paper, day, page, headline, address, *image = [p.strip() for p in text[7:].split('|')]
                day = date.fromisoformat(day)
                if address.split('_')[-1] != page or f'{day:%Y%m%d}' not in address:
                    raise ValueError('the address is for another page')
                meet['sources'].append((paper, day, page, headline, VIEWER.format(f'{day:%m%d%Y}', address), *clipping(*image or [None])))
            elif text.startswith('covers '):
                meet['covers'] = text[7:]
                if len(meet['covers']) > 600:
                    raise ValueError('over 600 characters')
            else:
                m = re.fullmatch(r'(boys|girls) (.+?): (.+)', text)
                for part in m[3].split(';'):
                    r = re.fullmatch(r'(\w+|-|\([\w, ]+\)) (\d+|\?)(?: (\S+))?', part.strip())
                    who = [] if r[1] == '-' else [w.strip() for w in r[1].strip('()').split(',')]
                    relay = r[1][0] in '-('
                    people = re.match(r'(\d)-Person', m[2])
                    if relay and len(who) not in (0, int(people[1]) if people else 4) or relay != ('Relay' in m[2]):
                        raise ValueError(part)
                    for w in who:
                        if athletes[w][2] != GENDER[m[1]] or athletes[w][3] < meet['date'].year:
                            raise ValueError(f'{w}: wrong team, or an earlier class year than this meet')
                    place = None if r[2] == '?' else int(r[2])
                    seconds, inches = mark(r[3], m[2])
                    if place is None and r[3] is None:
                        raise ValueError(part)
                    meet['results'].append((GENDER[m[1]], m[2], relay, who, place, seconds, inches))
        except (TypeError, ValueError, KeyError, OSError) as error:
            sys.exit(f'{path.name}:{number}: {error!r}\n  {text}')
    return athletes, meets


def values(rows):
    """INSERT takes at most 1,000 rows; none of these lists comes close, but say so if one does."""
    if len(rows) > 1000:
        sys.exit('more than 1,000 rows: split the file')
    return ',\n'.join('    (' + ', '.join(q(v) for v in row) + ')' for row in rows) + ';'


def build(path):
    athletes, meets = read(path)
    used = {w for m in meets for r in m['results'] for w in r[3]}
    if set(athletes) - used:
        sys.exit(f'listed but in no result: {sorted(set(athletes) - used)}')
    m_rows, s_rows, src, res, runners, n = [], [], [], [], [], 0
    for i, m in enumerate(meets, 1):
        year = m['date'].year
        m_rows.append((i, m['name'], str(m['date']), m['opponent'], {'home': 'Cloverleaf High School', 'unknown': 'Unknown Location'}.get(
            m['place'], f"{m['opponent']} High School" if m['place'] == 'away' else m['place']), f'{year - 1}-{year}', year, 2 if m['indoor'] else 1))
        s_rows += [(i, *s) for s in m['scores']]
        src += [(i, k, *map(str, s[:3]), s[3], m['covers'] if k == 1 else None, *s[4:]) for k, s in enumerate(m['sources'], 1)]
        for gender, event, relay, who, place, seconds, inches in m['results']:
            n += 1
            res.append((n, i, gender, event, None if relay else who[0], place, seconds, inches))
            runners += [(n, w) for w in who] if relay else []
    text = f"""-- Meets from old newspapers: {len(meets)} meets, {len(res)} results, {len(athletes)} athletes.
-- Written by scripts/newspaper-sql.py from {path.name}. Change that file, not this one.
-- Needs docs/migration_yard_events.sql and docs/migration_newspaper_meets.sql first.
-- Adds rows. The only changes to rows already there: where the results come from is kept as in the file, a result with no mark gets one, an
-- unknown location gets filled in, and an estimated class year moves to a later season the person is now known to have been on the team.
-- Running it again changes nothing.
SET NOCOUNT ON; SET XACT_ABORT ON;

CREATE TABLE #A (K NVARCHAR(40) COLLATE Latin1_General_CS_AS PRIMARY KEY, FirstName NVARCHAR(100), LastName NVARCHAR(100), Gender SMALLINT, Yr INT, OnFile BIT, Id INT);
INSERT #A (K, FirstName, LastName, Gender, Yr, OnFile) VALUES
{values([(k, a[0], a[1], a[2], a[3], int(a[4])) for k, a in athletes.items()])}

CREATE TABLE #M (N INT PRIMARY KEY, Name NVARCHAR(200), Dt DATE, Opponent NVARCHAR(200), Place NVARCHAR(200), Season NVARCHAR(100), Yr INT, Environment SMALLINT, Id INT, ParticipantId INT);
INSERT #M (N, Name, Dt, Opponent, Place, Season, Yr, Environment) VALUES
{values(m_rows)}

CREATE TABLE #S (N INT, Gender SMALLINT, Ours DECIMAL(8,2), Theirs DECIMAL(8,2), Place INT, FieldSize INT);
INSERT #S VALUES
{values(s_rows)}

CREATE TABLE #C (N INT, SortOrder INT, Publication NVARCHAR(150), PublishedOn DATE, Page NVARCHAR(20), Headline NVARCHAR(250), Covers NVARCHAR(600), Url NVARCHAR(500), ImagePath NVARCHAR(250), ImageWidth INT, ImageHeight INT);
INSERT #C VALUES
{values(src)}

-- One row per result: the person's short name, or none for a relay. No time and no distance means the paper gives only the place.
CREATE TABLE #R (R INT PRIMARY KEY, N INT, Gender SMALLINT, Event NVARCHAR(200), K NVARCHAR(40) COLLATE Latin1_General_CS_AS, Place INT, Seconds FLOAT, Inches FLOAT, EventId INT, PerformanceId INT);
INSERT #R (R, N, Gender, Event, K, Place, Seconds, Inches) VALUES
{values(res)}

CREATE TABLE #L (R INT, K NVARCHAR(40) COLLATE Latin1_General_CS_AS);
INSERT #L VALUES
{values(runners)}

-- What this will add.
UPDATE m SET Id = x.Id FROM #M m JOIN Meets x ON x.Name = m.Name AND CAST(x.Date AS date) = m.Dt;
UPDATE a SET Id = x.Id FROM #A a JOIN Athletes x ON x.FirstName = a.FirstName AND x.LastName = a.LastName AND x.Gender = a.Gender AND x.GraduationYear BETWEEN 1950 AND 1985;
UPDATE r SET EventId = e.Id FROM #R r JOIN Events e ON e.Name = r.Event AND e.Gender = r.Gender JOIN #M m ON m.N = r.N AND m.Environment = e.Environment;
IF EXISTS (SELECT 1 FROM #A WHERE OnFile = 1 AND Id IS NULL) THROW 50001, 'Someone marked "on file" is not on file', 1;
IF EXISTS (SELECT 1 FROM #R WHERE EventId IS NULL) BEGIN SELECT DISTINCT Event, Gender FROM #R WHERE EventId IS NULL; THROW 50002, 'An event is not on file', 1; END;
SELECT m.Dt AS Day, m.Name, m.Opponent, CASE WHEN m.Id IS NULL THEN 'new' ELSE 'on file' END AS Meet, (SELECT COUNT(*) FROM #R r WHERE r.N = m.N) AS Results FROM #M m ORDER BY m.Dt;
SELECT FirstName, LastName, Yr AS EstimatedClassYear FROM #A WHERE Id IS NULL ORDER BY Yr, LastName;

SELECT x.FirstName, x.LastName, x.GraduationYear AS EstimateNow, a.Yr AS LaterEstimate FROM #A a JOIN Athletes x ON x.Id = a.Id WHERE x.GraduationYearIsEstimate = 1 AND x.GraduationYear < a.Yr;

BEGIN TRANSACTION;

INSERT Seasons (Name, StartDate, EndDate, IsCurrentSeason, Status)
SELECT DISTINCT Season, DATEFROMPARTS(Yr - 1, 12, 1), DATEFROMPARTS(Yr, 6, 30), 0, 3 FROM #M WHERE Season NOT IN (SELECT Name FROM Seasons);

INSERT Schools (Name) SELECT DISTINCT Opponent FROM #M WHERE Opponent IS NOT NULL AND Opponent NOT IN (SELECT Name FROM Schools WHERE Deleted = 0);

INSERT Athletes (FirstName, LastName, Gender, GraduationYear, IsActive, GraduationYearIsEstimate)
SELECT FirstName, LastName, Gender, Yr, 0, 1 FROM #A WHERE Id IS NULL;
UPDATE a SET Id = x.Id FROM #A a JOIN Athletes x ON x.FirstName = a.FirstName AND x.LastName = a.LastName AND x.Gender = a.Gender AND x.GraduationYear BETWEEN 1950 AND 1985;

UPDATE x SET GraduationYear = a.Yr FROM #A a JOIN Athletes x ON x.Id = a.Id WHERE x.GraduationYearIsEstimate = 1 AND x.GraduationYear < a.Yr;

INSERT Meets (Name, Date, LocationId, Environment, HandTimed, SeasonId, EntryStatus, MeetType, ScoringTemplateId, MeetLevel)
SELECT m.Name, m.Dt, COALESCE((SELECT MIN(Id) FROM Locations WHERE Name = m.Place), (SELECT MIN(Id) FROM Locations WHERE Name = 'Unknown Location')),
    m.Environment, 1, s.Id, 3, CASE WHEN m.Opponent IS NULL THEN 3 ELSE 1 END, CASE WHEN m.Opponent IS NULL THEN NULL ELSE t.Id END, 1
FROM #M m JOIN Seasons s ON s.Name = m.Season LEFT JOIN ScoringTemplates t ON t.Name = 'Dual Meet (5-3-1)'
WHERE m.Id IS NULL ORDER BY m.Dt, m.N;
UPDATE m SET Id = x.Id FROM #M m JOIN Meets x ON x.Name = m.Name AND CAST(x.Date AS date) = m.Dt;

INSERT MeetParticipants (MeetId, SchoolId, SortOrder)
SELECT m.Id, c.Id, 0 FROM #M m JOIN Schools c ON c.Name = m.Opponent AND c.Deleted = 0
WHERE NOT EXISTS (SELECT 1 FROM MeetParticipants p WHERE p.MeetId = m.Id AND p.SchoolId = c.Id AND p.Deleted = 0);
UPDATE m SET ParticipantId = p.Id FROM #M m JOIN Schools c ON c.Name = m.Opponent AND c.Deleted = 0 JOIN MeetParticipants p ON p.MeetId = m.Id AND p.SchoolId = c.Id AND p.Deleted = 0;

INSERT MeetTeamResults (MeetId, Gender, OpponentMeetParticipantId, OurScore, OpponentScore, Place, FieldSize)
SELECT m.Id, s.Gender, m.ParticipantId, s.Ours, s.Theirs, s.Place, s.FieldSize FROM #S s JOIN #M m ON m.N = s.N
WHERE NOT EXISTS (SELECT 1 FROM MeetTeamResults t WHERE t.MeetId = m.Id AND t.Gender = s.Gender AND t.Deleted = 0);

UPDATE x SET LocationId = l.Id FROM Meets x JOIN #M m ON m.Id = x.Id JOIN Locations u ON u.Id = x.LocationId AND u.Name = 'Unknown Location'
CROSS APPLY (SELECT MIN(Id) AS Id FROM Locations WHERE Name = m.Place) l WHERE l.Id IS NOT NULL AND l.Id <> x.LocationId;

MERGE MeetSources AS x
USING (SELECT m.Id AS MeetId, c.* FROM #C c JOIN #M m ON m.N = c.N) AS c ON x.MeetId = c.MeetId AND x.SortOrder = c.SortOrder
WHEN MATCHED AND EXISTS (SELECT x.Publication, x.PublishedOn, x.Page, x.Headline, x.Covers, x.Url, x.ImagePath, x.ImageWidth, x.ImageHeight
    EXCEPT SELECT c.Publication, c.PublishedOn, c.Page, c.Headline, c.Covers, c.Url, c.ImagePath, c.ImageWidth, c.ImageHeight) THEN UPDATE SET Publication = c.Publication,
    PublishedOn = c.PublishedOn, Page = c.Page, Headline = c.Headline, Covers = c.Covers, Url = c.Url, ImagePath = c.ImagePath, ImageWidth = c.ImageWidth, ImageHeight = c.ImageHeight
WHEN NOT MATCHED THEN INSERT (MeetId, SortOrder, Publication, PublishedOn, Page, Headline, Covers, Url, HeldBy, ImagePath, ImageWidth, ImageHeight)
    VALUES (c.MeetId, c.SortOrder, c.Publication, c.PublishedOn, c.Page, c.Headline, c.Covers, c.Url, {q(HELD_BY)}, c.ImagePath, c.ImageWidth, c.ImageHeight);

-- A meet has one result per person and event, and one relay per event. A result that is there already is left as it is.
MERGE Performances AS p
USING (SELECT r.R, m.Id AS MeetId, r.EventId, a.Id AS AthleteId, r.Seconds, r.Inches FROM #R r JOIN #M m ON m.N = r.N LEFT JOIN #A a ON a.K = r.K) AS x
ON p.MeetId = x.MeetId AND p.EventId = x.EventId AND ISNULL(p.AthleteId, 0) = ISNULL(x.AthleteId, 0)
WHEN NOT MATCHED THEN INSERT (AthleteId, MeetId, EventId, TimeSeconds, DistanceInches, ResultStatus)
    VALUES (x.AthleteId, x.MeetId, x.EventId, x.Seconds, x.Inches, CASE WHEN x.Seconds IS NULL AND x.Inches IS NULL THEN 5 ELSE 0 END);
UPDATE r SET PerformanceId = p.Id FROM #R r JOIN #M m ON m.N = r.N LEFT JOIN #A a ON a.K = r.K
JOIN Performances p ON p.MeetId = m.Id AND p.EventId = r.EventId AND ISNULL(p.AthleteId, 0) = ISNULL(a.Id, 0);

UPDATE p SET TimeSeconds = r.Seconds, DistanceInches = r.Inches, ResultStatus = 0 FROM Performances p JOIN #R r ON r.PerformanceId = p.Id
WHERE p.ResultStatus = 5 AND (r.Seconds IS NOT NULL OR r.Inches IS NOT NULL);

INSERT PerformanceAthletes (PerformanceId, AthleteId)
SELECT r.PerformanceId, a.Id FROM #L l JOIN #R r ON r.R = l.R JOIN #A a ON a.K = l.K
WHERE NOT EXISTS (SELECT 1 FROM PerformanceAthletes x WHERE x.PerformanceId = r.PerformanceId);

-- Points as in the 5-3-1 dual template: a relay's go to each runner in full, or shared by four.
INSERT MeetPlacings (MeetId, PerformanceId, MeetParticipantId, Place, FullPoints, SplitPoints)
SELECT m.Id, r.PerformanceId, m.ParticipantId, r.Place, v.Points, CASE WHEN r.K IS NULL THEN v.Points / 4 ELSE v.Points END
FROM #R r JOIN #M m ON m.N = r.N
CROSS APPLY (SELECT CAST(CASE WHEN m.Opponent IS NULL THEN 0 WHEN r.Place = 1 THEN 5 WHEN r.Place = 2 THEN 3 WHEN r.Place = 3 THEN 1 ELSE 0 END AS DECIMAL(10,2)) AS Points) v
WHERE r.Place IS NOT NULL AND NOT EXISTS (SELECT 1 FROM MeetPlacings x WHERE x.PerformanceId = r.PerformanceId);

EXEC sp_RebuildLeaderboards;
COMMIT;

-- Should be empty: results where the site and the file disagree. Correct them in a script of their own.
SELECT m.Name, r.Event, r.K, p.TimeSeconds, r.Seconds, p.DistanceInches, r.Inches, g.Place AS PlaceOnSite, r.Place
FROM #R r JOIN #M m ON m.N = r.N JOIN Performances p ON p.Id = r.PerformanceId OUTER APPLY (SELECT MIN(Place) AS Place FROM MeetPlacings x WHERE x.PerformanceId = p.Id) g
WHERE ABS(ISNULL(p.TimeSeconds, 0) - ISNULL(r.Seconds, 0)) > 0.001 OR ABS(ISNULL(p.DistanceInches, 0) - ISNULL(r.Inches, 0)) > 0.001 OR ISNULL(g.Place, 0) <> ISNULL(r.Place, 0);
-- Should be empty: people or relay teams the site has at these meets and the file doesn't.
SELECT m.Name, e.Name AS Event, a.FirstName, a.LastName FROM #M m JOIN MeetSources c ON c.MeetId = m.Id AND c.SortOrder = 1 JOIN Performances p ON p.MeetId = m.Id
JOIN Events e ON e.Id = p.EventId LEFT JOIN Athletes a ON a.Id = p.AthleteId WHERE NOT EXISTS (SELECT 1 FROM #R r WHERE r.PerformanceId = p.Id);

SELECT m.Dt AS Day, m.Name, (SELECT COUNT(*) FROM Performances p WHERE p.MeetId = m.Id) AS Results, (SELECT COUNT(*) FROM MeetPlacings p WHERE p.MeetId = m.Id) AS Places,
    (SELECT COUNT(*) FROM MeetTeamResults t WHERE t.MeetId = m.Id) AS Scores, (SELECT COUNT(*) FROM MeetSources c WHERE c.MeetId = m.Id) AS Sources,
    (SELECT COUNT(*) FROM MeetSources c WHERE c.MeetId = m.Id AND c.ImagePath IS NOT NULL) AS Clippings FROM #M m ORDER BY m.Dt;
DROP TABLE #A, #M, #S, #C, #R, #L;
"""
    # Temp tables take tempdb's collation, which may differ from the site's.
    return re.sub(r'(NVARCHAR\(\d+\))(?! COLLATE)', r'\1 COLLATE DATABASE_DEFAULT', text)


source = Path(sys.argv[1])
source.with_suffix('.sql').write_text(build(source), encoding='utf-8', newline='\n')
print(source.with_suffix('.sql'))
