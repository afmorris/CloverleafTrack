-- Meets from old newspapers: 17 meets, 149 results, 40 athletes.
-- Written by scripts/newspaper-sql.py from 1961-1965.txt. Change that file, not this one.
-- Needs docs/migration_yard_events.sql and docs/migration_newspaper_meets.sql first.
-- Adds rows. The only changes to rows already there: a source gets its clipping, and an estimated class year moves to a later season the
-- person is now known to have been on the team. Running it again changes nothing.
SET NOCOUNT ON; SET XACT_ABORT ON;

CREATE TABLE #A (K NVARCHAR(40) COLLATE Latin1_General_CS_AS PRIMARY KEY, FirstName NVARCHAR(100) COLLATE DATABASE_DEFAULT, LastName NVARCHAR(100) COLLATE DATABASE_DEFAULT, Gender SMALLINT, Yr INT, OnFile BIT, Id INT);
INSERT #A (K, FirstName, LastName, Gender, Yr, OnFile) VALUES
    (N'Heffelfinger', N'Bill', N'Heffelfinger', 1, 1962, 1),
    (N'Longsdorf', N'Tom', N'Longsdorf', 1, 1962, 0),
    (N'Popovic', N'George', N'Popovic', 1, 1962, 0),
    (N'DeVoe', N'Larry', N'DeVoe', 1, 1961, 0),
    (N'Packard', N'Bob', N'Packard', 1, 1961, 0),
    (N'Anderson', N'Dick', N'Anderson', 1, 1962, 0),
    (N'Mann', N'Paul', N'Mann', 1, 1962, 0),
    (N'Martin', N'Neil', N'Martin', 1, 1962, 0),
    (N'Boggs', N'Roger', N'Boggs', 1, 1962, 0),
    (N'Kurjian', N'Jerry', N'Kurjian', 1, 1962, 0),
    (N'MNoble', N'Mike', N'Noble', 1, 1962, 0),
    (N'Dye', N'Jake', N'Dye', 1, 1964, 0),
    (N'CFriend', N'Carl', N'Friend', 1, 1963, 0),
    (N'Fisher', N'Don', N'Fisher', 1, 1963, 0),
    (N'Milkey', N'Fred', N'Milkey', 1, 1963, 0),
    (N'Hyde', N'Sandy', N'Hyde', 1, 1964, 0),
    (N'Hoops', N'Dave', N'Hoops', 1, 1964, 0),
    (N'Washburn', N'Jim', N'Washburn', 1, 1964, 0),
    (N'Kasel', N'Jim', N'Kasel', 1, 1964, 0),
    (N'Hamey', N'Bob', N'Hamey', 1, 1965, 0),
    (N'TBrown', N'Tim', N'Brown', 1, 1965, 0),
    (N'PBrown', N'Pat', N'Brown', 1, 1965, 0),
    (N'JBenson', N'John', N'Benson', 1, 1965, 0),
    (N'Funk', N'Tom', N'Funk', 1, 1965, 0),
    (N'Miller', N'Jim', N'Miller', 1, 1965, 0),
    (N'Schoenberger', N'Phil', N'Schoenberger', 1, 1965, 0),
    (N'Lance', N'Bud', N'Lance', 1, 1965, 0),
    (N'Norton', N'Warren', N'Norton', 1, 1975, 0),
    (N'Buda', N'John', N'Buda', 1, 1975, 0),
    (N'Alexander', N'John', N'Alexander', 1, 1975, 0),
    (N'Brown', N'Josh', N'Brown', 1, 1975, 0),
    (N'Rhodes', N'John', N'Rhodes', 1, 1975, 0),
    (N'Curran', N'Ted', N'Curran', 1, 1975, 0),
    (N'Prochaska', N'Dave', N'Prochaska', 1, 1975, 0),
    (N'Glenn', N'Bob', N'Glenn', 1, 1976, 0),
    (N'Jones', N'Jerry', N'Jones', 1, 1976, 0),
    (N'Grimm', N'Chuck', N'Grimm', 1, 1976, 0),
    (N'Bittner', N'Terry', N'Bittner', 1, 1976, 1),
    (N'Kindall', N'Mike', N'Kindall', 1, 1977, 0),
    (N'Snell', N'Scott', N'Snell', 1, 1977, 0);

CREATE TABLE #M (N INT PRIMARY KEY, Name NVARCHAR(200) COLLATE DATABASE_DEFAULT, Dt DATE, Opponent NVARCHAR(200) COLLATE DATABASE_DEFAULT, Place NVARCHAR(200) COLLATE DATABASE_DEFAULT, Season NVARCHAR(100) COLLATE DATABASE_DEFAULT, Yr INT, Id INT, ParticipantId INT);
INSERT #M (N, Name, Dt, Opponent, Place, Season, Yr) VALUES
    (1, N'1961 Wooster Dual', N'1961-04-18', N'Wooster', N'Wooster High School', N'1960-1961', 1961),
    (2, N'1961 Buckeye Dual', N'1961-04-20', N'Buckeye', N'Medina High School', N'1960-1961', 1961),
    (3, N'1961 Wadsworth Triangular', N'1961-05-04', NULL, N'Unknown Location', N'1960-1961', 1961),
    (4, N'1961 Medina Dual', N'1961-05-05', N'Medina', N'Medina High School', N'1960-1961', 1961),
    (5, N'1962 Wooster Dual', N'1962-04-12', N'Wooster', N'Wooster High School', N'1961-1962', 1962),
    (6, N'1962 Waynedale Dual', N'1962-04-17', N'Waynedale', N'Unknown Location', N'1961-1962', 1962),
    (7, N'1962 Buckeye Dual', N'1962-04-19', N'Buckeye', N'Buckeye High School', N'1961-1962', 1962),
    (8, N'1962 Medina-Highland Triangular', N'1962-05-01', NULL, N'Medina High School', N'1961-1962', 1962),
    (9, N'1963 Elyria-Medina Triangular', N'1963-04-25', NULL, N'Unknown Location', N'1962-1963', 1963),
    (10, N'1963 Medina Dual', N'1963-05-06', N'Medina', N'Medina High School', N'1962-1963', 1963),
    (11, N'1964 Waynedale Dual', N'1964-04-15', N'Waynedale', N'Waynedale High School', N'1963-1964', 1964),
    (12, N'1964 Buckeye Relays', N'1964-04-18', NULL, N'Buckeye High School', N'1963-1964', 1964),
    (13, N'1964 Elyria Quadrangular', N'1964-04-23', NULL, N'Unknown Location', N'1963-1964', 1964),
    (14, N'1965 Medina-Buckeye Triangular', N'1965-04-21', NULL, N'Medina High School', N'1964-1965', 1965),
    (15, N'1965 Buckeye Dual', N'1965-04-27', N'Buckeye', N'Buckeye High School', N'1964-1965', 1965),
    (16, N'1975 Buckeye Dual', N'1975-04-08', N'Buckeye', N'Unknown Location', N'1974-1975', 1975),
    (17, N'1975 Copley Dual', N'1975-04-10', N'Copley', N'Unknown Location', N'1974-1975', 1975);

CREATE TABLE #S (N INT, Gender SMALLINT, Ours DECIMAL(8,2), Theirs DECIMAL(8,2), Place INT, FieldSize INT);
INSERT #S VALUES
    (1, 1, 21.0, 97.0, NULL, NULL),
    (2, 1, 57.0, 62.0, NULL, NULL),
    (3, 1, 35.0, NULL, 2, 3),
    (4, 1, 71.0, 46.0, NULL, NULL),
    (5, 1, 20.0, 98.0, NULL, NULL),
    (6, 1, 63.0, 55.0, NULL, NULL),
    (7, 1, 32.0, 86.0, NULL, NULL),
    (8, 1, 60.0, NULL, 2, 3),
    (9, 1, 19.0, NULL, 3, 3),
    (10, 1, 24.0, 93.0, NULL, NULL),
    (11, 1, 52.0, 66.0, NULL, NULL),
    (12, 1, 4.0, NULL, NULL, NULL),
    (13, 1, 12.5, NULL, 4, 4),
    (14, 1, 49.0, NULL, 2, 3),
    (15, 1, 63.0, 55.0, NULL, NULL),
    (16, 1, 50.0, 77.0, NULL, NULL),
    (17, 1, 57.0, 70.0, NULL, NULL);

CREATE TABLE #C (N INT, SortOrder INT, Publication NVARCHAR(150) COLLATE DATABASE_DEFAULT, PublishedOn DATE, Page NVARCHAR(20) COLLATE DATABASE_DEFAULT, Headline NVARCHAR(250) COLLATE DATABASE_DEFAULT, Covers NVARCHAR(600) COLLATE DATABASE_DEFAULT, Url NVARCHAR(500) COLLATE DATABASE_DEFAULT, ImagePath NVARCHAR(250) COLLATE DATABASE_DEFAULT, ImageWidth INT, ImageHeight INT);
INSERT #C VALUES
    (1, 1, N'Medina County Gazette', N'1961-04-24', N'6', N'Heffelfinger''s Record Runs Go For Naught', N'The events where Cloverleaf''s points came from. The paper doesn''t give the day, so the date is an estimate. Larry DeVoe also placed in the 100, but we can''t read where.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04241961-04241961&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19610424_english_6&df=1&dt=1&cid=2992', NULL, NULL, NULL),
    (2, 1, N'Medina County Gazette', N'1961-04-24', N'6', N'Buckeye Trackmen Nip Colts, Hornets', N'A practice meet before the county meet, with Highland there too. The paper names Cloverleaf''s two double winners but gives no times or distances.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04241961-04241961&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19610424_english_6&df=1&dt=1&cid=2992', NULL, NULL, NULL),
    (3, 1, N'Medina County Gazette', N'1961-05-08', N'6', N'Bears Belt Bucks And Colts', N'The team scores (Wadsworth 79, Cloverleaf 35, Buckeye 33) and that Bill Heffelfinger won both sprints, with no times. The meet was at Wadsworth.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05081961-05081961&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19610508_english_6&df=1&dt=1&cid=2992', NULL, NULL, NULL),
    (4, 1, N'Medina County Gazette', N'1961-05-08', N'6', N'Colts Ramble By Bees', N'The first three in each event, and only the winner''s mark. Brown (first in the shot put), Kling, Fox, Honroth, Long and Beeman are left out because only their last names are printed. Neil Martin tied for third in the low hurdles and Bob Packard tied for first in the high jump.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05081961-05081961&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19610508_english_6&df=1&dt=1&cid=2992', NULL, NULL, NULL),
    (5, 1, N'Medina County Gazette', N'1962-04-16', N'6', N'''Heff'' Sets New Record in 440, Colts Bow, 98-20', N'Everyone who scored for Cloverleaf. Only the winners'' times are given.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04161962-04161962&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19620416_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1962-wooster-dual.webp', 628, 2303),
    (6, 1, N'Medina County Gazette', N'1962-04-23', N'4', N'Colts Nip Waynedale', N'Everyone who scored for Cloverleaf, with the winners'' marks. Hoops, who won the low hurdles in 24.6, and Bassett, second in the shot put, are left out because only their last names are printed. So are the relay runners, because we can''t name all four.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04231962-04231962&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19620423_english_4&df=1&dt=1&cid=2992', N'/img/clippings/1962-waynedale-dual.webp', 601, 1095),
    (7, 1, N'Medina County Gazette', N'1962-04-23', N'4', N'Bucks and Colts Set 14 Records', N'The first three in each event, and only the winner''s mark, at the first meet on Buckeye''s new track. The article says 11 seconds for the 100, the results 11.2. Boyd and Wood are left out because only their last names are printed, and Noble in the pole vault because the team had two. Roger Boggs tied for third.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04231962-04231962&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19620423_english_4&df=1&dt=1&cid=2992', N'/img/clippings/1962-buckeye-dual.webp', 1205, 3485),
    (8, 1, N'Medina County Gazette', N'1962-05-03', N'6', N'Late Rally Saves Medina Trackmen', N'The first four in each event, and only the winner''s mark. Medina had 64 points and Highland 23. Bill Heffelfinger was out with the flu. Hoops and P. Noble are left out because their first names aren''t printed. The mile relay was Hoops, McGhee, Mann and Longsdorf.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05031962-05031962&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19620503_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1962-medina-highland.webp', 1229, 2646),
    (9, 1, N'Medina County Gazette', N'1963-04-29', N'4', N'Elyrians Whip Bees And Colts', N'The team scores (Elyria 88, Medina 41, Cloverleaf 19) and Cloverleaf''s best three finishes. The other places aren''t given.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04291963-04291963&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19630429_english_4&df=1&dt=1&cid=2992', N'/img/clippings/1963-elyria-medina.webp', 668, 1484),
    (10, 1, N'Medina County Gazette', N'1963-05-09', N'6', N'Petrigala Sets Mark In Discus', N'The first three in each event, and only the winner''s mark. Cooper, Graham, Francis and Benson are left out because only their last names are printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05091963-05091963&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19630509_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1963-medina-dual.webp', 631, 3310),
    (11, 1, N'Medina County Gazette', N'1964-04-20', N'6', N'Waynedale Trackmen Tame Colts', N'Cloverleaf''s winners and the throwers behind them. Other second and third places aren''t given. The mile relay was Jake Dye, Rick McGhee, Sandy Hyde and Bates, whose first name isn''t printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04201964-04201964&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19640420_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1964-waynedale-dual.webp', 628, 1470),
    (12, 1, N'Medina County Gazette', N'1964-04-20', N'6', N'Buckeyes Ask For Trouble; Get It', N'Team results for 18 schools, in wind and rain. Cloverleaf was fourth in two relays: the two mile (Graham, Hyde, Kobelt and Brown) and the sprint medley, which isn''t listed here. No Cloverleaf times are given.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04201964-04201964&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19640420_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1964-buckeye-relays.webp', 1500, 1080),
    (13, 1, N'Medina County Gazette', N'1964-04-27', N'6', N'Elyria Tops Cloverleaf And Medina', N'The team scores (Elyria 92, Medina 27½, Midview 19, Cloverleaf 12½) and Cloverleaf''s second and third places, at Elyria. No Cloverleaf marks are given.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04271964-04271964&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19640427_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1964-elyria-quad.webp', 625, 1854),
    (14, 1, N'Medina County Gazette', N'1965-04-22', N'12', N'Bees Trackmen Win', N'The first three in each event, and only the winner''s mark. The paper gives one Brown four events; we split them between Pat (220, high jump) and Tim (880, low hurdles), who ran those events six days later. Redman, second in the mile, is left out because only a last name is printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04221965-04221965&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_leader_post_usa_ohio_medina_19650422_english_12&df=1&dt=1&cid=2992', N'/img/clippings/1965-medina-buckeye.webp', 1500, 2601),
    (15, 1, N'Medina County Gazette', N'1965-04-28', N'11', N'Buckeye''s Trackmen Bow To Cloverleaf', N'The first three in each event, and only the winner''s mark. Bates, Redman, Cooper and Schunn are left out because only their last names are printed, and Brown, second in the 100, because the team had two. Cloverleaf won the mile relay when Buckeye was disqualified.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04281965-04281965&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_leader_post_usa_ohio_medina_19650428_english_11&df=1&dt=1&cid=2992', N'/img/clippings/1965-buckeye-dual.webp', 1242, 3606),
    (16, 1, N'The Lodi Advertiser', N'1975-04-16', N'20', N'Track Team Unsuccessful At Two Meets', N'The first three in each event, and only the winner''s mark. Amheiser and Chapman are left out because only their last names are printed. Scott Snell tied Chapman for second in the high hurdles.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04161975-04161975&k=cloverleaf%20track&m=between&ord=k1&fn=the_lodi_advertiser_usa_ohio_lodi_19750416_english_20&df=1&dt=1&cid=2992', N'/img/clippings/1975-buckeye-copley.webp', 1500, 2252),
    (17, 1, N'The Lodi Advertiser', N'1975-04-16', N'20', N'Track Team Unsuccessful At Two Meets', N'The first three in each event, and only the winner''s mark. Billups (first in the pole vault), Amheiser, Friend and Jarrett are left out because only their last names are printed, and Curran, third in the two mile, because Ted Curran was a hurdler.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04161975-04161975&k=cloverleaf%20track&m=between&ord=k1&fn=the_lodi_advertiser_usa_ohio_lodi_19750416_english_20&df=1&dt=1&cid=2992', N'/img/clippings/1975-buckeye-copley.webp', 1500, 2252);

-- One row per result: the person's short name, or none for a relay. No time and no distance means the paper gives only the place.
CREATE TABLE #R (R INT PRIMARY KEY, N INT, Gender SMALLINT, Event NVARCHAR(200) COLLATE DATABASE_DEFAULT, K NVARCHAR(40) COLLATE Latin1_General_CS_AS, Place INT, Seconds FLOAT, Inches FLOAT, EventId INT, PerformanceId INT);
INSERT #R (R, N, Gender, Event, K, Place, Seconds, Inches) VALUES
    (1, 1, 1, N'100 Yards', N'Heffelfinger', 1, 10.2, NULL),
    (2, 1, 1, N'220 Yards', N'Heffelfinger', 1, 23.0, NULL),
    (3, 1, 1, N'220 Yards', N'DeVoe', 3, NULL, NULL),
    (4, 1, 1, N'4x220 Yard Relay', NULL, 1, 100.4, NULL),
    (5, 1, 1, N'Shot Put', N'Anderson', 3, NULL, NULL),
    (6, 1, 1, N'Discus', N'Anderson', 3, NULL, NULL),
    (7, 2, 1, N'100 Yards', N'Heffelfinger', 1, NULL, NULL),
    (8, 2, 1, N'220 Yards', N'Heffelfinger', 1, NULL, NULL),
    (9, 2, 1, N'Shot Put', N'Anderson', 1, NULL, NULL),
    (10, 2, 1, N'Discus', N'Anderson', 1, NULL, NULL),
    (11, 3, 1, N'100 Yards', N'Heffelfinger', 1, NULL, NULL),
    (12, 3, 1, N'220 Yards', N'Heffelfinger', 1, NULL, NULL),
    (13, 4, 1, N'120 Yard High Hurdles', N'Mann', 1, 19.2, NULL),
    (14, 4, 1, N'120 Yard High Hurdles', N'Martin', 2, NULL, NULL),
    (15, 4, 1, N'100 Yards', N'Heffelfinger', 1, 10.0, NULL),
    (16, 4, 1, N'100 Yards', N'DeVoe', 2, NULL, NULL),
    (17, 4, 1, N'4x220 Yard Relay', NULL, 1, 100.1, NULL),
    (18, 4, 1, N'440 Yards', N'Longsdorf', 1, 57.3, NULL),
    (19, 4, 1, N'440 Yards', N'Packard', 2, NULL, NULL),
    (20, 4, 1, N'180 Yard Low Hurdles', N'Mann', 1, 24.4, NULL),
    (21, 4, 1, N'180 Yard Low Hurdles', N'Martin', 3, NULL, NULL),
    (22, 4, 1, N'220 Yards', N'Heffelfinger', 1, 24.0, NULL),
    (23, 4, 1, N'220 Yards', N'DeVoe', 2, NULL, NULL),
    (24, 4, 1, N'High Jump', N'Packard', 1, NULL, 58.0),
    (25, 5, 1, N'100 Yards', N'Heffelfinger', 1, 10.3, NULL),
    (26, 5, 1, N'220 Yards', N'Heffelfinger', 1, 23.1, NULL),
    (27, 5, 1, N'440 Yards', N'Heffelfinger', 1, 52.5, NULL),
    (28, 5, 1, N'Shot Put', N'Anderson', 2, NULL, NULL),
    (29, 5, 1, N'180 Yard Low Hurdles', N'Mann', 3, NULL, NULL),
    (30, 5, 1, N'Long Jump', N'Longsdorf', 3, NULL, NULL),
    (31, 6, 1, N'100 Yards', N'Heffelfinger', 1, 10.4, NULL),
    (32, 6, 1, N'100 Yards', N'Kurjian', 3, NULL, NULL),
    (33, 6, 1, N'220 Yards', N'Heffelfinger', 1, 23.7, NULL),
    (34, 6, 1, N'440 Yards', N'Heffelfinger', 1, 56.9, NULL),
    (35, 6, 1, N'440 Yards', N'Kurjian', 2, NULL, NULL),
    (36, 6, 1, N'120 Yard High Hurdles', N'Mann', 1, 19.5, NULL),
    (37, 6, 1, N'Shot Put', N'Boggs', 1, NULL, 476.0),
    (38, 6, 1, N'Mile', N'Dye', 1, 320.0, NULL),
    (39, 6, 1, N'4x220 Yard Relay', NULL, 1, 105.4, NULL),
    (40, 6, 1, N'4x440 Yard Relay', NULL, 1, 241.0, NULL),
    (41, 6, 1, N'Pole Vault', N'Popovic', 2, NULL, NULL),
    (42, 6, 1, N'880 Yards', N'MNoble', 2, NULL, NULL),
    (43, 6, 1, N'Long Jump', N'Longsdorf', 3, NULL, NULL),
    (44, 6, 1, N'Discus', N'Boggs', 3, NULL, NULL),
    (45, 7, 1, N'100 Yards', N'Heffelfinger', 1, 11.2, NULL),
    (46, 7, 1, N'120 Yard High Hurdles', N'Mann', 3, NULL, NULL),
    (47, 7, 1, N'Mile', N'Dye', 3, NULL, NULL),
    (48, 7, 1, N'440 Yards', N'Heffelfinger', 1, 58.2, NULL),
    (49, 7, 1, N'Shot Put', N'Anderson', 2, NULL, NULL),
    (50, 7, 1, N'180 Yard Low Hurdles', N'Popovic', 2, NULL, NULL),
    (51, 7, 1, N'180 Yard Low Hurdles', N'Martin', 3, NULL, NULL),
    (52, 7, 1, N'880 Yards', N'MNoble', 2, NULL, NULL),
    (53, 7, 1, N'220 Yards', N'Heffelfinger', 1, 25.3, NULL),
    (54, 7, 1, N'220 Yards', N'Longsdorf', 3, NULL, NULL),
    (55, 7, 1, N'High Jump', N'Boggs', 3, NULL, NULL),
    (56, 7, 1, N'Discus', N'Anderson', 3, NULL, NULL),
    (57, 8, 1, N'120 Yard High Hurdles', N'Mann', 2, NULL, NULL),
    (58, 8, 1, N'100 Yards', N'Kurjian', 3, NULL, NULL),
    (59, 8, 1, N'Mile', N'Dye', 2, NULL, NULL),
    (60, 8, 1, N'4x220 Yard Relay', NULL, 2, NULL, NULL),
    (61, 8, 1, N'440 Yards', N'Longsdorf', 3, NULL, NULL),
    (62, 8, 1, N'180 Yard Low Hurdles', N'Mann', 1, 24.6, NULL),
    (63, 8, 1, N'880 Yards', N'MNoble', 2, NULL, NULL),
    (64, 8, 1, N'880 Yards', N'CFriend', 3, NULL, NULL),
    (65, 8, 1, N'220 Yards', N'Kurjian', 2, NULL, NULL),
    (66, 8, 1, N'4x440 Yard Relay', NULL, 1, 234.4, NULL),
    (67, 8, 1, N'Shot Put', N'Boggs', 1, NULL, 507.0),
    (68, 8, 1, N'Shot Put', N'Anderson', 2, NULL, NULL),
    (69, 8, 1, N'Discus', N'Boggs', 1, NULL, 1298.0),
    (70, 8, 1, N'Discus', N'Anderson', 2, NULL, NULL),
    (71, 8, 1, N'Long Jump', N'MNoble', 4, NULL, NULL),
    (72, 8, 1, N'High Jump', N'Boggs', 3, NULL, NULL),
    (73, 8, 1, N'High Jump', N'Anderson', 4, NULL, NULL),
    (74, 8, 1, N'Pole Vault', N'MNoble', 4, NULL, NULL),
    (75, 9, 1, N'Discus', N'Fisher', 1, NULL, 1507.0),
    (76, 9, 1, N'Mile', N'Dye', 2, NULL, NULL),
    (77, 9, 1, N'880 Yards', N'CFriend', 2, NULL, NULL),
    (78, 10, 1, N'Mile', N'Dye', 1, 302.4, NULL),
    (79, 10, 1, N'440 Yards', N'Hyde', 3, NULL, NULL),
    (80, 10, 1, N'880 Yards', N'CFriend', 1, 133.2, NULL),
    (81, 10, 1, N'Shot Put', N'Fisher', 2, NULL, NULL),
    (82, 10, 1, N'Discus', N'Fisher', 3, NULL, NULL),
    (83, 10, 1, N'High Jump', N'Milkey', 3, NULL, NULL),
    (84, 11, 1, N'Mile', N'Dye', 1, 309.0, NULL),
    (85, 11, 1, N'4x440 Yard Relay', NULL, 1, 234.0, NULL),
    (86, 11, 1, N'4x220 Yard Relay', NULL, 1, 104.9, NULL),
    (87, 11, 1, N'Shot Put', N'JBenson', 1, NULL, 505.0),
    (88, 11, 1, N'Shot Put', N'Kasel', 3, NULL, NULL),
    (89, 11, 1, N'Discus', N'Hyde', 1, NULL, 1297.0),
    (90, 11, 1, N'Discus', N'Funk', 2, NULL, NULL),
    (91, 11, 1, N'880 Yards', N'TBrown', 1, 140.0, NULL),
    (92, 12, 1, N'4x880 Yard Relay', NULL, 4, NULL, NULL),
    (93, 13, 1, N'Mile', N'Dye', 2, NULL, NULL),
    (94, 13, 1, N'220 Yards', N'Hoops', 3, NULL, NULL),
    (95, 13, 1, N'Shot Put', N'JBenson', 3, NULL, NULL),
    (96, 14, 1, N'120 Yard High Hurdles', N'Miller', 1, 16.7, NULL),
    (97, 14, 1, N'100 Yards', N'Schoenberger', 1, 10.6, NULL),
    (98, 14, 1, N'100 Yards', N'Lance', 3, NULL, NULL),
    (99, 14, 1, N'4x220 Yard Relay', NULL, 1, 97.5, NULL),
    (100, 14, 1, N'180 Yard Low Hurdles', N'TBrown', 2, NULL, NULL),
    (101, 14, 1, N'180 Yard Low Hurdles', N'Miller', 3, NULL, NULL),
    (102, 14, 1, N'880 Yards', N'TBrown', 2, NULL, NULL),
    (103, 14, 1, N'880 Yards', N'Miller', 3, NULL, NULL),
    (104, 14, 1, N'220 Yards', N'PBrown', 1, 23.7, NULL),
    (105, 14, 1, N'Shot Put', N'JBenson', 2, NULL, NULL),
    (106, 14, 1, N'Long Jump', N'Miller', 2, NULL, NULL),
    (107, 14, 1, N'High Jump', N'PBrown', 2, NULL, NULL),
    (108, 14, 1, N'Pole Vault', N'Hamey', 1, NULL, 120.0),
    (109, 15, 1, N'100 Yards', N'Lance', 1, 11.1, NULL),
    (110, 15, 1, N'220 Yards', N'PBrown', 1, 23.3, NULL),
    (111, 15, 1, N'220 Yards', N'Lance', 2, NULL, NULL),
    (112, 15, 1, N'880 Yards', N'TBrown', 1, 135.0, NULL),
    (113, 15, 1, N'4x440 Yard Relay', NULL, 1, NULL, NULL),
    (114, 15, 1, N'4x220 Yard Relay', NULL, 1, 100.0, NULL),
    (115, 15, 1, N'180 Yard Low Hurdles', N'TBrown', 1, 22.8, NULL),
    (116, 15, 1, N'180 Yard Low Hurdles', N'Miller', 2, NULL, NULL),
    (117, 15, 1, N'120 Yard High Hurdles', N'Miller', 1, 17.2, NULL),
    (118, 15, 1, N'High Jump', N'PBrown', 3, NULL, NULL),
    (119, 15, 1, N'Pole Vault', N'Hamey', 1, NULL, 114.0),
    (120, 15, 1, N'Long Jump', N'Miller', 3, NULL, NULL),
    (121, 15, 1, N'Discus', N'Funk', 2, NULL, NULL),
    (122, 16, 1, N'Shot Put', N'Buda', 3, NULL, NULL),
    (123, 16, 1, N'Discus', N'Jones', 3, NULL, NULL),
    (124, 16, 1, N'High Jump', N'Snell', 1, NULL, 66.0),
    (125, 16, 1, N'120 Yard High Hurdles', N'Snell', 2, NULL, NULL),
    (126, 16, 1, N'Mile', N'Norton', 1, 291.8, NULL),
    (127, 16, 1, N'Mile', N'Glenn', 3, NULL, NULL),
    (128, 16, 1, N'440 Yards', N'Bittner', 1, 54.9, NULL),
    (129, 16, 1, N'440 Yards', N'Grimm', 3, NULL, NULL),
    (130, 16, 1, N'180 Yard Low Hurdles', N'Curran', 2, NULL, NULL),
    (131, 16, 1, N'880 Yards', N'Norton', 1, 129.6, NULL),
    (132, 16, 1, N'880 Yards', N'Prochaska', 3, NULL, NULL),
    (133, 16, 1, N'220 Yards', N'Rhodes', 1, 25.5, NULL),
    (134, 16, 1, N'Two Mile', N'Kindall', 1, 645.4, NULL),
    (135, 16, 1, N'4x440 Yard Relay', NULL, 1, 227.7, NULL),
    (136, 17, 1, N'Long Jump', N'Bittner', 1, NULL, 228.0),
    (137, 17, 1, N'High Jump', N'Snell', 2, NULL, NULL),
    (138, 17, 1, N'High Jump', N'Alexander', 3, NULL, NULL),
    (139, 17, 1, N'Discus', N'Jones', 1, NULL, 1483.5),
    (140, 17, 1, N'Discus', N'Alexander', 2, NULL, NULL),
    (141, 17, 1, N'Shot Put', N'Brown', 1, NULL, 556.25),
    (142, 17, 1, N'Shot Put', N'Buda', 3, NULL, NULL),
    (143, 17, 1, N'Mile', N'Norton', 1, 291.2, NULL),
    (144, 17, 1, N'Mile', N'Glenn', 2, NULL, NULL),
    (145, 17, 1, N'440 Yards', N'Bittner', 2, NULL, NULL),
    (146, 17, 1, N'880 Yards', N'Norton', 1, 127.5, NULL),
    (147, 17, 1, N'880 Yards', N'Grimm', 3, NULL, NULL),
    (148, 17, 1, N'220 Yards', N'Rhodes', 2, NULL, NULL),
    (149, 17, 1, N'Two Mile', N'Kindall', 1, 626.8, NULL);

CREATE TABLE #L (R INT, K NVARCHAR(40) COLLATE Latin1_General_CS_AS);
INSERT #L VALUES
    (4, N'Packard'),
    (4, N'Longsdorf'),
    (4, N'DeVoe'),
    (4, N'Heffelfinger'),
    (86, N'Hamey'),
    (86, N'Hoops'),
    (86, N'Washburn'),
    (86, N'TBrown'),
    (114, N'TBrown'),
    (114, N'Miller'),
    (114, N'Lance'),
    (114, N'PBrown'),
    (135, N'Grimm'),
    (135, N'Rhodes'),
    (135, N'Glenn'),
    (135, N'Prochaska');

-- What this will add.
UPDATE m SET Id = x.Id FROM #M m JOIN Meets x ON x.Name = m.Name AND CAST(x.Date AS date) = m.Dt;
UPDATE a SET Id = x.Id FROM #A a JOIN Athletes x ON x.FirstName = a.FirstName AND x.LastName = a.LastName AND x.Gender = a.Gender AND x.GraduationYear BETWEEN 1950 AND 1985;
UPDATE r SET EventId = e.Id FROM #R r JOIN Events e ON e.Name = r.Event AND e.Gender = r.Gender AND e.Environment = 1;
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
    1, 1, s.Id, 3, CASE WHEN m.Opponent IS NULL THEN 3 ELSE 1 END, CASE WHEN m.Opponent IS NULL THEN NULL ELSE t.Id END, 1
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

INSERT MeetSources (MeetId, SortOrder, Publication, PublishedOn, Page, Headline, Covers, Url, HeldBy, ImagePath, ImageWidth, ImageHeight)
SELECT m.Id, c.SortOrder, c.Publication, c.PublishedOn, c.Page, c.Headline, c.Covers, c.Url, N'Medina County District Library', c.ImagePath, c.ImageWidth, c.ImageHeight FROM #C c JOIN #M m ON m.N = c.N
WHERE NOT EXISTS (SELECT 1 FROM MeetSources x WHERE x.MeetId = m.Id AND x.Publication = c.Publication AND x.PublishedOn = c.PublishedOn AND ISNULL(x.Headline, '') = ISNULL(c.Headline, ''));
UPDATE x SET ImagePath = c.ImagePath, ImageWidth = c.ImageWidth, ImageHeight = c.ImageHeight
FROM #C c JOIN #M m ON m.N = c.N JOIN MeetSources x ON x.MeetId = m.Id AND x.Publication = c.Publication AND x.PublishedOn = c.PublishedOn AND ISNULL(x.Headline, '') = ISNULL(c.Headline, '')
WHERE c.ImagePath IS NOT NULL AND (x.ImagePath IS NULL OR x.ImagePath <> c.ImagePath OR x.ImageWidth <> c.ImageWidth OR x.ImageHeight <> c.ImageHeight);

-- A meet has one result per person and event, and one relay per event. A result that is there already is left as it is.
MERGE Performances AS p
USING (SELECT r.R, m.Id AS MeetId, r.EventId, a.Id AS AthleteId, r.Seconds, r.Inches FROM #R r JOIN #M m ON m.N = r.N LEFT JOIN #A a ON a.K = r.K) AS x
ON p.MeetId = x.MeetId AND p.EventId = x.EventId AND ISNULL(p.AthleteId, 0) = ISNULL(x.AthleteId, 0)
WHEN NOT MATCHED THEN INSERT (AthleteId, MeetId, EventId, TimeSeconds, DistanceInches, ResultStatus)
    VALUES (x.AthleteId, x.MeetId, x.EventId, x.Seconds, x.Inches, CASE WHEN x.Seconds IS NULL AND x.Inches IS NULL THEN 5 ELSE 0 END);
UPDATE r SET PerformanceId = p.Id FROM #R r JOIN #M m ON m.N = r.N LEFT JOIN #A a ON a.K = r.K
JOIN Performances p ON p.MeetId = m.Id AND p.EventId = r.EventId AND ISNULL(p.AthleteId, 0) = ISNULL(a.Id, 0);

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

SELECT m.Dt AS Day, m.Name, (SELECT COUNT(*) FROM Performances p WHERE p.MeetId = m.Id) AS Results, (SELECT COUNT(*) FROM MeetPlacings p WHERE p.MeetId = m.Id) AS Places,
    (SELECT COUNT(*) FROM MeetTeamResults t WHERE t.MeetId = m.Id) AS Scores, (SELECT COUNT(*) FROM MeetSources c WHERE c.MeetId = m.Id) AS Sources,
    (SELECT COUNT(*) FROM MeetSources c WHERE c.MeetId = m.Id AND c.ImagePath IS NOT NULL) AS Clippings FROM #M m ORDER BY m.Dt;
DROP TABLE #A, #M, #S, #C, #R, #L;
