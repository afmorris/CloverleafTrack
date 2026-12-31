-- Meets from old newspapers: 26 meets, 269 results, 34 athletes.
-- Written by scripts/newspaper-sql.py from 1961-1965.txt. Change that file, not this one.
-- Needs docs/migration_yard_events.sql and docs/migration_newspaper_meets.sql first.
-- Adds rows. The only changes to rows already there: where the results come from is kept as in the file, a result with no mark gets one, an
-- unknown location gets filled in, and an estimated class year moves to a later season the person is now known to have been on the team.
-- Running it again changes nothing.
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
    (N'Shook', N'Bill', N'Shook', 1, 1961, 0),
    (N'Forney', N'Larry', N'Forney', 1, 1961, 0),
    (N'McPartland', N'Gary', N'McPartland', 1, 1964, 0),
    (N'McGhee', N'Rick', N'McGhee', 1, 1964, 0),
    (N'Hyde', N'Sandy', N'Hyde', 1, 1964, 0),
    (N'Hoops', N'Dave', N'Hoops', 1, 1964, 0),
    (N'Washburn', N'Jim', N'Washburn', 1, 1964, 0),
    (N'Kasel', N'Jim', N'Kasel', 1, 1964, 0),
    (N'Hamey', N'Bob', N'Hamey', 1, 1965, 0),
    (N'TBrown', N'Tim', N'Brown', 1, 1965, 0),
    (N'PBrown', N'Pat', N'Brown', 1, 1965, 0),
    (N'TeBrown', N'Terry', N'Brown', 1, 1965, 0),
    (N'DBates', N'Don', N'Bates', 1, 1965, 0),
    (N'Biefelt', N'Bruce', N'Biefelt', 1, 1965, 0),
    (N'JBenson', N'John', N'Benson', 1, 1965, 0),
    (N'Funk', N'Tom', N'Funk', 1, 1965, 0),
    (N'Miller', N'Jim', N'Miller', 1, 1965, 0),
    (N'Schoenberger', N'Phil', N'Schoenberger', 1, 1965, 0),
    (N'Lance', N'Bud', N'Lance', 1, 1965, 0);

CREATE TABLE #M (N INT PRIMARY KEY, Name NVARCHAR(200) COLLATE DATABASE_DEFAULT, Dt DATE, Opponent NVARCHAR(200) COLLATE DATABASE_DEFAULT, Place NVARCHAR(200) COLLATE DATABASE_DEFAULT, Season NVARCHAR(100) COLLATE DATABASE_DEFAULT, Yr INT, Environment SMALLINT, Id INT, ParticipantId INT);
INSERT #M (N, Name, Dt, Opponent, Place, Season, Yr, Environment) VALUES
    (1, N'1961 Wooster Dual', N'1961-04-18', N'Wooster', N'Wooster High School', N'1960-1961', 1961, 1),
    (2, N'1961 Buckeye-Highland Triangular', N'1961-04-20', NULL, N'Medina High School', N'1960-1961', 1961, 1),
    (3, N'1961 Wadsworth Triangular', N'1961-05-04', NULL, N'Unknown Location', N'1960-1961', 1961, 1),
    (4, N'1961 Medina Dual', N'1961-05-05', N'Medina', N'Medina High School', N'1960-1961', 1961, 1),
    (5, N'1961 Medina County Meet', N'1961-05-12', NULL, N'Medina High School', N'1960-1961', 1961, 1),
    (6, N'1962 Wooster Dual', N'1962-04-12', N'Wooster', N'Wooster High School', N'1961-1962', 1962, 1),
    (7, N'1962 Waynedale Dual', N'1962-04-17', N'Waynedale', N'Unknown Location', N'1961-1962', 1962, 1),
    (8, N'1962 Buckeye Dual', N'1962-04-19', N'Buckeye', N'Buckeye High School', N'1961-1962', 1962, 1),
    (9, N'1962 Medina-Highland Triangular', N'1962-05-01', NULL, N'Medina High School', N'1961-1962', 1962, 1),
    (10, N'1962 Medina County Meet', N'1962-05-10', NULL, N'Buckeye High School', N'1961-1962', 1962, 1),
    (11, N'1962 Medina Relays', N'1962-05-12', NULL, N'Medina High School', N'1961-1962', 1962, 1),
    (12, N'1963 Elyria-Medina Triangular', N'1963-04-25', NULL, N'Unknown Location', N'1962-1963', 1963, 1),
    (13, N'1963 Medina County Meet', N'1963-05-02', NULL, N'Buckeye High School', N'1962-1963', 1963, 1),
    (14, N'1963 Medina Dual', N'1963-05-06', N'Medina', N'Medina High School', N'1962-1963', 1963, 1),
    (15, N'1964 Waynedale Dual', N'1964-04-15', N'Waynedale', N'Waynedale High School', N'1963-1964', 1964, 1),
    (16, N'1964 Buckeye Relays', N'1964-04-18', NULL, N'Buckeye High School', N'1963-1964', 1964, 1),
    (17, N'1964 Elyria Quadrangular', N'1964-04-23', NULL, N'Unknown Location', N'1963-1964', 1964, 1),
    (18, N'1964 Medina-Highland Triangular', N'1964-04-29', NULL, N'Medina High School', N'1963-1964', 1964, 1),
    (19, N'1964 Medina Relays', N'1964-05-09', NULL, N'Medina High School', N'1963-1964', 1964, 1),
    (20, N'1964 Medina County Meet', N'1964-05-20', NULL, N'Buckeye High School', N'1963-1964', 1964, 1),
    (21, N'1965 Wooster Dual', N'1965-04-02', N'Wooster', N'Wooster High School', N'1964-1965', 1965, 1),
    (22, N'1965 Medina-Buckeye Triangular', N'1965-04-21', NULL, N'Medina High School', N'1964-1965', 1965, 1),
    (23, N'1965 Waynedale-Northwestern Triangular', N'1965-04-23', NULL, N'Unknown Location', N'1964-1965', 1965, 1),
    (24, N'1965 Buckeye Dual', N'1965-04-27', N'Buckeye', N'Buckeye High School', N'1964-1965', 1965, 1),
    (25, N'1965 Medina Relays', N'1965-05-01', NULL, N'Medina High School', N'1964-1965', 1965, 1),
    (26, N'1965 Wadsworth Dual', N'1965-05-07', N'Wadsworth', N'Cloverleaf High School', N'1964-1965', 1965, 1);

CREATE TABLE #S (N INT, Gender SMALLINT, Ours DECIMAL(8,2), Theirs DECIMAL(8,2), Place INT, FieldSize INT);
INSERT #S VALUES
    (1, 1, 21.0, 97.0, NULL, NULL),
    (2, 1, 57.67, NULL, 2, 3),
    (3, 1, 35.0, NULL, 2, 3),
    (4, 1, 71.0, 46.0, NULL, NULL),
    (5, 1, 52.5, NULL, 2, 5),
    (6, 1, 20.0, 98.0, NULL, NULL),
    (7, 1, 63.0, 55.0, NULL, NULL),
    (8, 1, 32.0, 86.0, NULL, NULL),
    (9, 1, 60.0, NULL, 2, 3),
    (10, 1, 66.5, NULL, 2, 5),
    (11, 1, 59.0, NULL, 2, 5),
    (12, 1, 19.0, NULL, 3, 3),
    (13, 1, 29.5, NULL, 3, 5),
    (14, 1, 24.0, 93.0, NULL, NULL),
    (15, 1, 52.0, 66.0, NULL, NULL),
    (16, 1, 4.0, NULL, NULL, NULL),
    (17, 1, 12.5, NULL, 4, 4),
    (18, 1, 35.0, NULL, 2, 3),
    (19, 1, 32.0, NULL, 4, 6),
    (20, 1, 38.5, NULL, 3, 5),
    (21, 1, 38.0, 80.0, NULL, NULL),
    (22, 1, 49.0, NULL, 2, 3),
    (23, 1, 64.5, NULL, 1, 3),
    (24, 1, 63.0, 55.0, NULL, NULL),
    (25, 1, 35.5, NULL, 3, 7),
    (26, 1, 23.0, 95.0, NULL, NULL);

CREATE TABLE #C (N INT, SortOrder INT, Publication NVARCHAR(150) COLLATE DATABASE_DEFAULT, PublishedOn DATE, Page NVARCHAR(20) COLLATE DATABASE_DEFAULT, Headline NVARCHAR(250) COLLATE DATABASE_DEFAULT, Covers NVARCHAR(600) COLLATE DATABASE_DEFAULT, Url NVARCHAR(500) COLLATE DATABASE_DEFAULT, ImagePath NVARCHAR(250) COLLATE DATABASE_DEFAULT, ImageWidth INT, ImageHeight INT);
INSERT #C VALUES
    (1, 1, N'Medina County Gazette', N'1961-04-24', N'6', N'Heffelfinger''s Record Runs Go For Naught', N'The events where Cloverleaf''s points came from. The paper doesn''t give the day, so the date is an estimate.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04241961-04241961&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19610424_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1961-wooster-dual.webp', 1256, 1057),
    (2, 1, N'Medina County Gazette', N'1961-04-24', N'6', N'Buckeye Trackmen Nip Colts, Hornets', N'The first four in each event, and only the winner''s mark. Buckeye scored 62⅓, Cloverleaf 57⅔ and Highland 16⅓ in this warm-up for the county meet. The 100 is printed as "10 8.5", read here as 10.85. Paul Mann tied for first in the low hurdles. Time ran out before the pole vault, so its places were conceded. Kling, Brown and Noble are left out because only their last names are printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04241961-04241961&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19610424_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1961-buckeye-highland.webp', 1262, 3774),
    (3, 1, N'Medina County Gazette', N'1961-05-08', N'6', N'Bears Belt Bucks And Colts', N'The first three in each event, and only the winner''s mark, at Wadsworth. Wadsworth scored 79, Cloverleaf 35 and Buckeye 33. Kling, third in the mile, and Noble, third in the pole vault, are left out because only their last names are printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05081961-05081961&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19610508_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1961-wadsworth.webp', 638, 2249),
    (4, 1, N'Medina County Gazette', N'1961-05-08', N'6', N'Colts Ramble By Bees', N'The first three in each event, and only the winner''s mark. Brown (first in the shot put), Kling, Fox, Honroth, Long and Beeman are left out because only their last names are printed. Neil Martin tied for third in the low hurdles and Bob Packard tied for first in the high jump.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05081961-05081961&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19610508_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1961-medina-dual.webp', 638, 2457),
    (5, 1, N'Medina County Gazette', N'1961-05-15', N'6', N'Nine Marks Set As Bucks Overpower County Rivals', N'The first five in each event, and only the winner''s mark. Buckeye won with 92.5 points; Highland had 34.5, Brunswick 26 and Black River 4. The paper calls the shot put and 880 yard relay county meet records. Paul Mann tied for second and Bob Packard for fifth. Kling, Long and Noble are left out because only their last names are printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05151961-05151961&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19610515_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1961-county-meet.webp', 1500, 1761),
    (6, 1, N'Medina County Gazette', N'1962-04-16', N'6', N'''Heff'' Sets New Record in 440, Colts Bow, 98-20', N'Everyone who scored for Cloverleaf. Only the winners'' times are given.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04161962-04161962&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19620416_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1962-wooster-dual.webp', 628, 2303),
    (7, 1, N'Medina County Gazette', N'1962-04-23', N'4', N'Colts Nip Waynedale', N'Everyone who scored for Cloverleaf, with the winners'' marks. Hoops, who won the low hurdles in 24.6, and Bassett, second in the shot put, are left out because only their last names are printed. The Lodi paper gives the 880 yard relay as Hoops, Popovic, Wood and Longsdorf.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04231962-04231962&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19620423_english_4&df=1&dt=1&cid=2992', N'/img/clippings/1962-waynedale-dual.webp', 601, 1095),
    (7, 2, N'The Lodi Advertiser', N'1962-04-27', N'1', N'Colts defeated by Buckeye, 86-32', NULL, N'https://mcdl.historyarchives.online/viewer?i=f&d=04271962-04271962&k=cloverleaf%20track&m=between&ord=k1&fn=the_lodi_advertiser_usa_ohio_lodi_19620427_english_1&df=1&dt=1&cid=2992', N'/img/clippings/1962-lodi.webp', 678, 1813),
    (8, 1, N'Medina County Gazette', N'1962-04-23', N'4', N'Bucks and Colts Set 14 Records', N'The first three in each event, and only the winner''s mark, at the first meet on Buckeye''s new track. The article says 11 seconds for the 100, the results 11.2. Boyd and Wood are left out because only their last names are printed, and Noble in the pole vault because the team had two. Roger Boggs tied for third.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04231962-04231962&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19620423_english_4&df=1&dt=1&cid=2992', N'/img/clippings/1962-buckeye-dual.webp', 1205, 3485),
    (8, 2, N'The Lodi Advertiser', N'1962-04-27', N'1', N'Colts defeated by Buckeye, 86-32', NULL, N'https://mcdl.historyarchives.online/viewer?i=f&d=04271962-04271962&k=cloverleaf%20track&m=between&ord=k1&fn=the_lodi_advertiser_usa_ohio_lodi_19620427_english_1&df=1&dt=1&cid=2992', N'/img/clippings/1962-lodi.webp', 678, 1813),
    (9, 1, N'Medina County Gazette', N'1962-05-03', N'6', N'Late Rally Saves Medina Trackmen', N'The first four in each event, and only the winner''s mark. Medina had 64 points and Highland 23. Bill Heffelfinger was out with the flu. Hoops and P. Noble are left out because their first names aren''t printed. The mile relay was Hoops, McGhee, Mann and Longsdorf.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05031962-05031962&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19620503_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1962-medina-highland.webp', 1229, 2646),
    (10, 1, N'Medina County Gazette', N'1962-05-14', N'6', N'Nine Records Smashed As Buckeye Cindermen Snare Title Third Time', N'The first five in each event, and only the winner''s mark. Buckeye won with 93 points; Highland had 25, Brunswick 24.5 and Black River 7. Bill Heffelfinger''s 21.8 in the 220 was in Wednesday''s qualifying, a county meet record; he won the final in 22.3. Mike Noble tied for second in the pole vault. Hoops, fifth in the high hurdles, is left out because only his last name is printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05141962-05141962&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19620514_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1962-county-meet.webp', 1500, 3599),
    (11, 1, N'Medina County Gazette', N'1962-05-14', N'6', N'McCourt''s Wins Pace Murphymen In Medina Relays', N'The first five in each event, and only the winner''s mark. Buckeye scored 65, Medina 53.5, Brunswick 36 and Highland 17.5. Bill Heffelfinger fell at the end of the 100 and was treated in hospital, then came back for a relay. His time is printed as "10:3.5", read here as 10.35. The 440 yard relay was third. H. Noble, second in the pole vault, is left out because no first name is printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05141962-05141962&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19620514_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1962-medina-relays.webp', 1290, 3861),
    (12, 1, N'Medina County Gazette', N'1963-04-29', N'4', N'Elyrians Whip Bees And Colts', N'The team scores (Elyria 88, Medina 41, Cloverleaf 19) and Cloverleaf''s best three finishes. The other places aren''t given.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04291963-04291963&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19630429_english_4&df=1&dt=1&cid=2992', N'/img/clippings/1963-elyria-medina.webp', 668, 1484),
    (13, 1, N'Medina County Gazette', N'1963-05-06', N'6', N'Witenhafer Wins Four Events As Six Records Fall', N'The first five in each event, and only the winner''s mark. Buckeye won with 95.5 points; Brunswick had 37.5, Black River 24.5 and Highland 23. Don Fisher''s shot put was a county meet record. Rick McGhee tied for fifth in the 440. Francis, fifth in the 220, and Miller, fourth and fifth in the hurdles, are left out because only their last names are printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05061963-05061963&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19630506_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1963-county-meet.webp', 1256, 5540),
    (14, 1, N'Medina County Gazette', N'1963-05-09', N'6', N'Petrigala Sets Mark In Discus', N'The first three in each event, and only the winner''s mark. Cooper, Graham, Francis and Benson are left out because only their last names are printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05091963-05091963&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19630509_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1963-medina-dual.webp', 631, 3310),
    (15, 1, N'Medina County Gazette', N'1964-04-20', N'6', N'Waynedale Trackmen Tame Colts', N'Cloverleaf''s winners and the throwers behind them. Other second and third places aren''t given. The mile relay was Jake Dye, Rick McGhee, Sandy Hyde and Bates, whose first name isn''t printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04201964-04201964&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19640420_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1964-waynedale-dual.webp', 628, 1470),
    (16, 1, N'Medina County Gazette', N'1964-04-20', N'6', N'Buckeyes Ask For Trouble; Get It', N'Team results for 18 schools, in wind and rain. Cloverleaf was fourth in two relays: the two mile (Graham, Hyde, Kobelt and Brown) and the sprint medley, which isn''t listed here. No Cloverleaf times are given.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04201964-04201964&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19640420_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1964-buckeye-relays.webp', 1500, 1080),
    (17, 1, N'Medina County Gazette', N'1964-04-27', N'6', N'Elyria Tops Cloverleaf And Medina', N'The team scores (Elyria 92, Medina 27½, Midview 19, Cloverleaf 12½) and Cloverleaf''s second and third places, at Elyria. No Cloverleaf marks are given.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04271964-04271964&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19640427_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1964-elyria-quad.webp', 625, 1854),
    (18, 1, N'Medina County Gazette', N'1964-04-30', N'6', N'Visitors Whipped By Bee Trackmen', N'The first four in each event, and only the winner''s mark, on a rain-soaked track. Medina scored 93 and Highland 16. Kobelt, second in the 880, Garman and Sakne are left out because only their last names are printed. So is Brown, fourth in the 100 and the 880, because more than one Brown was at the school.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04301964-04301964&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19640430_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1964-medina-highland.webp', 1256, 2031),
    (19, 1, N'Medina County Gazette', N'1964-05-11', N'6', N'Bradway and Norris Pace Medina In Relays', N'Cloverleaf''s places, with the winners'' marks. Medina won with 82 points; Wadsworth had 66, Buckeye 34, Brunswick 21 and Highland 3. The 440 yard relay was third. Kobelt and Graham are left out because only their last names are printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05111964-05111964&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19640511_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1964-medina-relays.webp', 1500, 726),
    (20, 1, N'Medina County Gazette', N'1964-05-25', N'6', N'Buck Trackmen Take Fifth Title', N'The first five in each event, and only the winner''s mark. Buckeye scored 71.25, Black River 52, Brunswick 37 and Highland 11. McGhee, Hyde, Bates and Dye won the mile relay, but the paper doesn''t say which Bates. Sandy Hyde tied for second in the 440 and Bob Hamey for fifth in the pole vault. Graham, Kobelt and Brown are left out because only their last names are printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05251964-05251964&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_usa_ohio_medina_19640525_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1964-county-meet.webp', 1500, 759),
    (21, 1, N'Medina County Gazette', N'1965-04-05', N'8', N'General Tracksters Spill Cloverleaf 80-38 in Dual', N'The first three in each event but the mile, and only the winner''s mark. Phil Schoenberger, Tim Brown and Pat Brown swept the 100. The article mentions a third Brown, Terry, in the 880.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04051965-04051965&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_leader_post_usa_ohio_medina_19650405_english_8&df=1&dt=1&cid=2992', N'/img/clippings/1965-wooster-dual.webp', 1500, 1716),
    (22, 1, N'Medina County Gazette', N'1965-04-22', N'12', N'Bees Trackmen Win', N'The first three in each event, and only the winner''s mark. The paper gives one Brown four events; we split them between Pat (220, high jump), Tim (low hurdles) and Terry (880), who did those events at other meets that spring. Redman, second in the mile, is left out because only a last name is printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04221965-04221965&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_leader_post_usa_ohio_medina_19650422_english_12&df=1&dt=1&cid=2992', N'/img/clippings/1965-medina-buckeye.webp', 1500, 2601),
    (23, 1, N'Medina County Gazette', N'1965-04-24', N'8', N'Cloverleaf Trackmen Trim Bears, Huskies', N'The first four in each event, and only the winner''s mark. Waynedale scored 45.5 and Northwestern 38. Cooper, tied for third in the high hurdles, and Rebman, third in the mile, are left out because only their last names are printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04241965-04241965&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_leader_post_usa_ohio_medina_19650424_english_8&df=1&dt=1&cid=2992', N'/img/clippings/1965-waynedale-northwestern.webp', 1256, 2075),
    (24, 1, N'Medina County Gazette', N'1965-04-28', N'11', N'Buckeye''s Trackmen Bow To Cloverleaf', N'The first three in each event, and only the winner''s mark. Redman, Cooper and Schunn are left out because only their last names are printed, and Brown, second in the 100, because the team had three. Cloverleaf won the mile relay when Buckeye was disqualified.', N'https://mcdl.historyarchives.online/viewer?i=f&d=04281965-04281965&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_leader_post_usa_ohio_medina_19650428_english_11&df=1&dt=1&cid=2992', N'/img/clippings/1965-buckeye-dual.webp', 1242, 3606),
    (25, 1, N'Medina County Gazette', N'1965-05-03', N'9', N'Nine Records Fall as Bears Win Relays', N'The two Cloverleaf winners, Jim Miller and Phil Schoenberger, and the marks from Friday''s qualifying. No Cloverleaf times are given for Saturday''s finals, and no other places. Wadsworth won with 81 points; Medina had 49, Brunswick 29, Buckeye 24, Black River 17.5 and Highland 3.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05031965-05031965&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_leader_post_usa_ohio_medina_19650503_english_9&df=1&dt=1&cid=2992', N'/img/clippings/1965-medina-relays.webp', 1500, 454),
    (25, 2, N'Medina County Gazette', N'1965-05-01', N'8', N'Bears Leading In Prelims', NULL, N'https://mcdl.historyarchives.online/viewer?i=f&d=05011965-05011965&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_leader_post_usa_ohio_medina_19650501_english_8&df=1&dt=1&cid=2992', N'/img/clippings/1965-medina-relays-prelims.webp', 1500, 1084),
    (26, 1, N'Medina County Gazette', N'1965-05-08', N'6', N'Bears Take Eleventh', N'The first three in each event, and only the winner''s mark. Rebman, Kobelt and Schunn are left out because only their last names are printed.', N'https://mcdl.historyarchives.online/viewer?i=f&d=05081965-05081965&k=cloverleaf%20track&m=between&ord=k1&fn=medina_county_gazette_leader_post_usa_ohio_medina_19650508_english_6&df=1&dt=1&cid=2992', N'/img/clippings/1965-wadsworth-dual.webp', 1500, 1423);

-- One row per result: the person's short name, or none for a relay. No time and no distance means the paper gives only the place.
CREATE TABLE #R (R INT PRIMARY KEY, N INT, Gender SMALLINT, Event NVARCHAR(200) COLLATE DATABASE_DEFAULT, K NVARCHAR(40) COLLATE Latin1_General_CS_AS, Place INT, Seconds FLOAT, Inches FLOAT, EventId INT, PerformanceId INT);
INSERT #R (R, N, Gender, Event, K, Place, Seconds, Inches) VALUES
    (1, 1, 1, N'100 Yards', N'Heffelfinger', 1, 10.2, NULL),
    (2, 1, 1, N'100 Yards', N'DeVoe', 2, NULL, NULL),
    (3, 1, 1, N'220 Yards', N'Heffelfinger', 1, 23.0, NULL),
    (4, 1, 1, N'220 Yards', N'DeVoe', 3, NULL, NULL),
    (5, 1, 1, N'4x220 Yard Relay', NULL, 1, 100.4, NULL),
    (6, 1, 1, N'Shot Put', N'Anderson', 3, NULL, NULL),
    (7, 1, 1, N'Discus', N'Anderson', 3, NULL, NULL),
    (8, 2, 1, N'120 Yard High Hurdles', N'Mann', 3, NULL, NULL),
    (9, 2, 1, N'120 Yard High Hurdles', N'Martin', 4, NULL, NULL),
    (10, 2, 1, N'100 Yards', N'Heffelfinger', 1, 10.85, NULL),
    (11, 2, 1, N'100 Yards', N'DeVoe', 2, NULL, NULL),
    (12, 2, 1, N'Mile', N'Shook', 3, NULL, NULL),
    (13, 2, 1, N'4x220 Yard Relay', NULL, 1, 99.1, NULL),
    (14, 2, 1, N'4x440 Yard Relay', NULL, 2, NULL, NULL),
    (15, 2, 1, N'180 Yard Low Hurdles', N'Mann', 1, 25.15, NULL),
    (16, 2, 1, N'440 Yards', N'Popovic', 3, NULL, NULL),
    (17, 2, 1, N'880 Yards', N'Forney', 2, NULL, NULL),
    (18, 2, 1, N'220 Yards', N'Heffelfinger', 1, NULL, NULL),
    (19, 2, 1, N'Shot Put', N'Anderson', 1, NULL, 494.5),
    (20, 2, 1, N'Discus', N'Anderson', 1, NULL, 1314.0),
    (21, 2, 1, N'Pole Vault', N'Popovic', 3, NULL, NULL),
    (22, 3, 1, N'120 Yard High Hurdles', N'Mann', 3, NULL, NULL),
    (23, 3, 1, N'100 Yards', N'Heffelfinger', 1, 10.8, NULL),
    (24, 3, 1, N'100 Yards', N'DeVoe', 2, NULL, NULL),
    (25, 3, 1, N'4x220 Yard Relay', NULL, 1, 100.0, NULL),
    (26, 3, 1, N'220 Yards', N'Heffelfinger', 1, 24.0, NULL),
    (27, 3, 1, N'220 Yards', N'DeVoe', 2, NULL, NULL),
    (28, 3, 1, N'Shot Put', N'Anderson', 2, NULL, NULL),
    (29, 4, 1, N'120 Yard High Hurdles', N'Mann', 1, 19.2, NULL),
    (30, 4, 1, N'120 Yard High Hurdles', N'Martin', 2, NULL, NULL),
    (31, 4, 1, N'100 Yards', N'Heffelfinger', 1, 10.6, NULL),
    (32, 4, 1, N'100 Yards', N'DeVoe', 2, NULL, NULL),
    (33, 4, 1, N'4x220 Yard Relay', NULL, 1, 100.1, NULL),
    (34, 4, 1, N'440 Yards', N'Longsdorf', 1, 57.3, NULL),
    (35, 4, 1, N'440 Yards', N'Packard', 2, NULL, NULL),
    (36, 4, 1, N'180 Yard Low Hurdles', N'Mann', 1, 24.4, NULL),
    (37, 4, 1, N'180 Yard Low Hurdles', N'Martin', 3, NULL, NULL),
    (38, 4, 1, N'220 Yards', N'Heffelfinger', 1, 24.0, NULL),
    (39, 4, 1, N'220 Yards', N'DeVoe', 2, NULL, NULL),
    (40, 4, 1, N'High Jump', N'Packard', 1, NULL, 58.0),
    (41, 5, 1, N'120 Yard High Hurdles', N'Mann', 2, NULL, NULL),
    (42, 5, 1, N'120 Yard High Hurdles', N'Martin', 5, NULL, NULL),
    (43, 5, 1, N'100 Yards', N'Heffelfinger', 1, 10.4, NULL),
    (44, 5, 1, N'100 Yards', N'DeVoe', 2, NULL, NULL),
    (45, 5, 1, N'Shot Put', N'Anderson', 1, NULL, 523.0),
    (46, 5, 1, N'4x220 Yard Relay', NULL, 1, 95.7, NULL),
    (47, 5, 1, N'440 Yards', N'Longsdorf', 3, NULL, NULL),
    (48, 5, 1, N'440 Yards', N'Packard', 4, NULL, NULL),
    (49, 5, 1, N'180 Yard Low Hurdles', N'Mann', 3, NULL, NULL),
    (50, 5, 1, N'880 Yards', N'Forney', 5, NULL, NULL),
    (51, 5, 1, N'220 Yards', N'Heffelfinger', 1, 23.5, NULL),
    (52, 5, 1, N'220 Yards', N'DeVoe', 2, NULL, NULL),
    (53, 5, 1, N'4x440 Yard Relay', NULL, 2, NULL, NULL),
    (54, 5, 1, N'High Jump', N'Packard', 5, NULL, NULL),
    (55, 6, 1, N'100 Yards', N'Heffelfinger', 1, 10.3, NULL),
    (56, 6, 1, N'220 Yards', N'Heffelfinger', 1, 23.1, NULL),
    (57, 6, 1, N'440 Yards', N'Heffelfinger', 1, 52.5, NULL),
    (58, 6, 1, N'Shot Put', N'Anderson', 2, NULL, NULL),
    (59, 6, 1, N'180 Yard Low Hurdles', N'Mann', 3, NULL, NULL),
    (60, 6, 1, N'Long Jump', N'Longsdorf', 3, NULL, NULL),
    (61, 7, 1, N'100 Yards', N'Heffelfinger', 1, 10.4, NULL),
    (62, 7, 1, N'100 Yards', N'Kurjian', 3, NULL, NULL),
    (63, 7, 1, N'220 Yards', N'Heffelfinger', 1, 23.7, NULL),
    (64, 7, 1, N'440 Yards', N'Heffelfinger', 1, 56.9, NULL),
    (65, 7, 1, N'440 Yards', N'Kurjian', 2, NULL, NULL),
    (66, 7, 1, N'120 Yard High Hurdles', N'Mann', 1, 19.5, NULL),
    (67, 7, 1, N'Shot Put', N'Boggs', 1, NULL, 476.0),
    (68, 7, 1, N'Mile', N'Dye', 1, 320.0, NULL),
    (69, 7, 1, N'4x220 Yard Relay', NULL, 1, 105.4, NULL),
    (70, 7, 1, N'4x440 Yard Relay', NULL, 1, 241.0, NULL),
    (71, 7, 1, N'Pole Vault', N'Popovic', 2, NULL, NULL),
    (72, 7, 1, N'880 Yards', N'MNoble', 2, NULL, NULL),
    (73, 7, 1, N'Long Jump', N'Longsdorf', 3, NULL, NULL),
    (74, 7, 1, N'Discus', N'Boggs', 3, NULL, NULL),
    (75, 8, 1, N'100 Yards', N'Heffelfinger', 1, 11.2, NULL),
    (76, 8, 1, N'120 Yard High Hurdles', N'Mann', 3, NULL, NULL),
    (77, 8, 1, N'Mile', N'Dye', 3, NULL, NULL),
    (78, 8, 1, N'440 Yards', N'Heffelfinger', 1, 58.2, NULL),
    (79, 8, 1, N'Shot Put', N'Anderson', 2, NULL, NULL),
    (80, 8, 1, N'180 Yard Low Hurdles', N'Popovic', 2, NULL, NULL),
    (81, 8, 1, N'180 Yard Low Hurdles', N'Martin', 3, NULL, NULL),
    (82, 8, 1, N'880 Yards', N'MNoble', 2, NULL, NULL),
    (83, 8, 1, N'220 Yards', N'Heffelfinger', 1, 25.3, NULL),
    (84, 8, 1, N'220 Yards', N'Longsdorf', 3, NULL, NULL),
    (85, 8, 1, N'High Jump', N'Boggs', 3, NULL, NULL),
    (86, 8, 1, N'Discus', N'Anderson', 3, NULL, NULL),
    (87, 9, 1, N'120 Yard High Hurdles', N'Mann', 2, NULL, NULL),
    (88, 9, 1, N'100 Yards', N'Kurjian', 3, NULL, NULL),
    (89, 9, 1, N'Mile', N'Dye', 2, NULL, NULL),
    (90, 9, 1, N'4x220 Yard Relay', NULL, 2, NULL, NULL),
    (91, 9, 1, N'440 Yards', N'Longsdorf', 3, NULL, NULL),
    (92, 9, 1, N'180 Yard Low Hurdles', N'Mann', 1, 24.6, NULL),
    (93, 9, 1, N'880 Yards', N'MNoble', 2, NULL, NULL),
    (94, 9, 1, N'880 Yards', N'CFriend', 3, NULL, NULL),
    (95, 9, 1, N'220 Yards', N'Kurjian', 2, NULL, NULL),
    (96, 9, 1, N'4x440 Yard Relay', NULL, 1, 234.4, NULL),
    (97, 9, 1, N'Shot Put', N'Boggs', 1, NULL, 507.0),
    (98, 9, 1, N'Shot Put', N'Anderson', 2, NULL, NULL),
    (99, 9, 1, N'Discus', N'Boggs', 1, NULL, 1298.0),
    (100, 9, 1, N'Discus', N'Anderson', 2, NULL, NULL),
    (101, 9, 1, N'Long Jump', N'MNoble', 4, NULL, NULL),
    (102, 9, 1, N'High Jump', N'Boggs', 3, NULL, NULL),
    (103, 9, 1, N'High Jump', N'Anderson', 4, NULL, NULL),
    (104, 9, 1, N'Pole Vault', N'MNoble', 4, NULL, NULL),
    (105, 10, 1, N'100 Yards', N'Heffelfinger', 1, 10.1, NULL),
    (106, 10, 1, N'100 Yards', N'Kurjian', 4, NULL, NULL),
    (107, 10, 1, N'220 Yards', N'Heffelfinger', 1, 21.8, NULL),
    (108, 10, 1, N'220 Yards', N'Kurjian', 3, NULL, NULL),
    (109, 10, 1, N'440 Yards', N'Heffelfinger', 1, 51.6, NULL),
    (110, 10, 1, N'440 Yards', N'Longsdorf', 4, NULL, NULL),
    (111, 10, 1, N'880 Yards', N'MNoble', 3, NULL, NULL),
    (112, 10, 1, N'Mile', N'Dye', 4, NULL, NULL),
    (113, 10, 1, N'180 Yard Low Hurdles', N'Mann', 5, NULL, NULL),
    (114, 10, 1, N'120 Yard High Hurdles', N'Mann', 2, NULL, NULL),
    (115, 10, 1, N'4x440 Yard Relay', NULL, 2, NULL, NULL),
    (116, 10, 1, N'4x220 Yard Relay', NULL, 2, NULL, NULL),
    (117, 10, 1, N'Discus', N'Boggs', 4, NULL, NULL),
    (118, 10, 1, N'Long Jump', N'Longsdorf', 5, NULL, NULL),
    (119, 10, 1, N'Shot Put', N'Boggs', 1, NULL, 512.5),
    (120, 10, 1, N'Shot Put', N'Anderson', 2, NULL, NULL),
    (121, 10, 1, N'Pole Vault', N'MNoble', 2, NULL, NULL),
    (122, 10, 1, N'High Jump', N'Anderson', 2, NULL, NULL),
    (123, 10, 1, N'High Jump', N'Boggs', 4, NULL, NULL),
    (124, 11, 1, N'120 Yard High Hurdles', N'Mann', 2, NULL, NULL),
    (125, 11, 1, N'100 Yards', N'Heffelfinger', 1, 10.35, NULL),
    (126, 11, 1, N'100 Yards', N'Kurjian', 3, NULL, NULL),
    (127, 11, 1, N'Mile', N'Dye', 5, NULL, NULL),
    (128, 11, 1, N'4x220 Yard Relay', NULL, 2, NULL, NULL),
    (129, 11, 1, N'4x110 Yard Relay', NULL, 3, NULL, NULL),
    (130, 11, 1, N'4x440 Yard Relay', NULL, 1, 219.5, NULL),
    (131, 11, 1, N'180 Yard Low Hurdles', N'Mann', 2, NULL, NULL),
    (132, 11, 1, N'880 Yards', N'MNoble', 3, NULL, NULL),
    (133, 11, 1, N'880 Yards', N'CFriend', 5, NULL, NULL),
    (134, 11, 1, N'220 Yards', N'Kurjian', 1, 24.55, NULL),
    (135, 11, 1, N'220 Yards', N'MNoble', 5, NULL, NULL),
    (136, 11, 1, N'Shot Put', N'Boggs', 1, NULL, 512.5),
    (137, 11, 1, N'Shot Put', N'Anderson', 5, NULL, NULL),
    (138, 11, 1, N'Discus', N'Boggs', 3, NULL, NULL),
    (139, 11, 1, N'High Jump', N'Anderson', 2, NULL, NULL),
    (140, 12, 1, N'Discus', N'Fisher', 1, NULL, 1507.0),
    (141, 12, 1, N'Mile', N'Dye', 2, NULL, NULL),
    (142, 12, 1, N'880 Yards', N'CFriend', 2, NULL, NULL),
    (143, 13, 1, N'440 Yards', N'McGhee', 5, NULL, NULL),
    (144, 13, 1, N'880 Yards', N'CFriend', 2, NULL, NULL),
    (145, 13, 1, N'Mile', N'Dye', 4, NULL, NULL),
    (146, 13, 1, N'4x440 Yard Relay', NULL, 3, NULL, NULL),
    (147, 13, 1, N'4x220 Yard Relay', NULL, 3, NULL, NULL),
    (148, 13, 1, N'Shot Put', N'Fisher', 1, NULL, 553.5),
    (149, 13, 1, N'Discus', N'Fisher', 3, NULL, NULL),
    (150, 13, 1, N'Discus', N'Hyde', 4, NULL, NULL),
    (151, 13, 1, N'Long Jump', N'Milkey', 2, NULL, NULL),
    (152, 13, 1, N'Long Jump', N'McGhee', 4, NULL, NULL),
    (153, 14, 1, N'Mile', N'Dye', 1, 302.4, NULL),
    (154, 14, 1, N'440 Yards', N'Hyde', 3, NULL, NULL),
    (155, 14, 1, N'880 Yards', N'CFriend', 1, 133.2, NULL),
    (156, 14, 1, N'Shot Put', N'Fisher', 2, NULL, NULL),
    (157, 14, 1, N'Discus', N'Fisher', 3, NULL, NULL),
    (158, 14, 1, N'High Jump', N'Milkey', 3, NULL, NULL),
    (159, 15, 1, N'Mile', N'Dye', 1, 309.0, NULL),
    (160, 15, 1, N'4x440 Yard Relay', NULL, 1, 234.0, NULL),
    (161, 15, 1, N'4x220 Yard Relay', NULL, 1, 104.9, NULL),
    (162, 15, 1, N'Shot Put', N'JBenson', 1, NULL, 505.0),
    (163, 15, 1, N'Shot Put', N'Kasel', 3, NULL, NULL),
    (164, 15, 1, N'Discus', N'Hyde', 1, NULL, 1297.0),
    (165, 15, 1, N'Discus', N'Funk', 2, NULL, NULL),
    (166, 15, 1, N'880 Yards', N'TBrown', 1, 140.0, NULL),
    (167, 16, 1, N'4x880 Yard Relay', NULL, 4, NULL, NULL),
    (168, 17, 1, N'Mile', N'Dye', 2, NULL, NULL),
    (169, 17, 1, N'220 Yards', N'Hoops', 3, NULL, NULL),
    (170, 17, 1, N'Shot Put', N'JBenson', 3, NULL, NULL),
    (171, 18, 1, N'100 Yards', N'Hoops', 3, NULL, NULL),
    (172, 18, 1, N'440 Yards', N'McGhee', 3, NULL, NULL),
    (173, 18, 1, N'Mile', N'Dye', 1, 293.7, NULL),
    (174, 18, 1, N'4x440 Yard Relay', NULL, 2, NULL, NULL),
    (175, 18, 1, N'4x220 Yard Relay', NULL, 2, NULL, NULL),
    (176, 18, 1, N'120 Yard High Hurdles', N'JBenson', 4, NULL, NULL),
    (177, 18, 1, N'180 Yard Low Hurdles', N'Hoops', 2, NULL, NULL),
    (178, 18, 1, N'180 Yard Low Hurdles', N'TBrown', 3, NULL, NULL),
    (179, 18, 1, N'Shot Put', N'JBenson', 2, NULL, NULL),
    (180, 18, 1, N'Shot Put', N'Kasel', 4, NULL, NULL),
    (181, 18, 1, N'Discus', N'McPartland', 4, NULL, NULL),
    (182, 18, 1, N'Long Jump', N'McGhee', 4, NULL, NULL),
    (183, 19, 1, N'220 Yards', N'Hoops', 4, NULL, NULL),
    (184, 19, 1, N'440 Yards', N'McGhee', 3, NULL, NULL),
    (185, 19, 1, N'Mile', N'Dye', 1, 289.5, NULL),
    (186, 19, 1, N'180 Yard Low Hurdles', N'Hoops', 4, NULL, NULL),
    (187, 19, 1, N'4x220 Yard Relay', NULL, 3, NULL, NULL),
    (188, 19, 1, N'4x110 Yard Relay', NULL, 3, NULL, NULL),
    (189, 19, 1, N'4x440 Yard Relay', NULL, 3, NULL, NULL),
    (190, 19, 1, N'Discus', N'Hyde', 1, NULL, 1534.0),
    (191, 20, 1, N'Shot Put', N'JBenson', 3, NULL, NULL),
    (192, 20, 1, N'Discus', N'Hyde', 2, NULL, NULL),
    (193, 20, 1, N'Pole Vault', N'Hamey', 5, NULL, NULL),
    (194, 20, 1, N'Mile', N'Dye', 1, 288.8, NULL),
    (195, 20, 1, N'440 Yards', N'McGhee', 1, 54.6, NULL),
    (196, 20, 1, N'440 Yards', N'Hyde', 2, NULL, NULL),
    (197, 20, 1, N'220 Yards', N'Hoops', 5, NULL, NULL),
    (198, 20, 1, N'4x220 Yard Relay', NULL, 2, NULL, NULL),
    (199, 20, 1, N'4x440 Yard Relay', NULL, 1, 224.2, NULL),
    (200, 21, 1, N'100 Yards', N'Schoenberger', 1, 10.8, NULL),
    (201, 21, 1, N'100 Yards', N'TBrown', 2, NULL, NULL),
    (202, 21, 1, N'100 Yards', N'PBrown', 3, NULL, NULL),
    (203, 21, 1, N'120 Yard High Hurdles', N'Miller', 2, NULL, NULL),
    (204, 21, 1, N'440 Yards', N'Schoenberger', 2, NULL, NULL),
    (205, 21, 1, N'180 Yard Low Hurdles', N'Miller', 2, NULL, NULL),
    (206, 21, 1, N'180 Yard Low Hurdles', N'TBrown', 3, NULL, NULL),
    (207, 21, 1, N'880 Yards', N'TeBrown', 2, NULL, NULL),
    (208, 21, 1, N'220 Yards', N'Lance', 2, NULL, NULL),
    (209, 21, 1, N'220 Yards', N'Schoenberger', 3, NULL, NULL),
    (210, 21, 1, N'Shot Put', N'JBenson', 2, NULL, NULL),
    (211, 21, 1, N'Discus', N'Funk', 3, NULL, NULL),
    (212, 21, 1, N'Pole Vault', N'Hamey', 2, NULL, NULL),
    (213, 21, 1, N'High Jump', N'PBrown', 1, NULL, 66.0),
    (214, 22, 1, N'120 Yard High Hurdles', N'Miller', 1, 16.7, NULL),
    (215, 22, 1, N'100 Yards', N'Schoenberger', 1, 10.6, NULL),
    (216, 22, 1, N'100 Yards', N'Lance', 3, NULL, NULL),
    (217, 22, 1, N'4x220 Yard Relay', NULL, 1, 97.5, NULL),
    (218, 22, 1, N'180 Yard Low Hurdles', N'TBrown', 2, NULL, NULL),
    (219, 22, 1, N'180 Yard Low Hurdles', N'Miller', 3, NULL, NULL),
    (220, 22, 1, N'880 Yards', N'TeBrown', 2, NULL, NULL),
    (221, 22, 1, N'880 Yards', N'Miller', 3, NULL, NULL),
    (222, 22, 1, N'220 Yards', N'PBrown', 1, 23.7, NULL),
    (223, 22, 1, N'Shot Put', N'JBenson', 2, NULL, NULL),
    (224, 22, 1, N'Long Jump', N'Miller', 2, NULL, NULL),
    (225, 22, 1, N'High Jump', N'PBrown', 2, NULL, NULL),
    (226, 22, 1, N'Pole Vault', N'Hamey', 1, NULL, 120.0),
    (227, 23, 1, N'120 Yard High Hurdles', N'Miller', 1, 16.9, NULL),
    (228, 23, 1, N'100 Yards', N'Schoenberger', 2, NULL, NULL),
    (229, 23, 1, N'100 Yards', N'Lance', 3, NULL, NULL),
    (230, 23, 1, N'4x220 Yard Relay', NULL, 1, 101.0, NULL),
    (231, 23, 1, N'180 Yard Low Hurdles', N'TBrown', 1, 22.8, NULL),
    (232, 23, 1, N'180 Yard Low Hurdles', N'Miller', 2, NULL, NULL),
    (233, 23, 1, N'440 Yards', N'Schoenberger', 2, NULL, NULL),
    (234, 23, 1, N'440 Yards', N'DBates', 4, NULL, NULL),
    (235, 23, 1, N'220 Yards', N'PBrown', 1, 23.5, NULL),
    (236, 23, 1, N'220 Yards', N'Schoenberger', 3, NULL, NULL),
    (237, 23, 1, N'880 Yards', N'TeBrown', 1, 136.2, NULL),
    (238, 23, 1, N'4x440 Yard Relay', NULL, 1, NULL, NULL),
    (239, 23, 1, N'Shot Put', N'JBenson', 1, NULL, 522.0),
    (240, 23, 1, N'Discus', N'Funk', 3, NULL, NULL),
    (241, 23, 1, N'Pole Vault', N'Hamey', 2, NULL, NULL),
    (242, 23, 1, N'High Jump', N'PBrown', 1, NULL, 65.0),
    (243, 23, 1, N'Long Jump', N'Miller', 3, NULL, NULL),
    (244, 24, 1, N'100 Yards', N'Lance', 1, 11.1, NULL),
    (245, 24, 1, N'220 Yards', N'PBrown', 1, 23.3, NULL),
    (246, 24, 1, N'220 Yards', N'Lance', 2, NULL, NULL),
    (247, 24, 1, N'440 Yards', N'DBates', 3, NULL, NULL),
    (248, 24, 1, N'880 Yards', N'TeBrown', 1, 135.0, NULL),
    (249, 24, 1, N'4x440 Yard Relay', NULL, 1, NULL, NULL),
    (250, 24, 1, N'4x220 Yard Relay', NULL, 1, 100.0, NULL),
    (251, 24, 1, N'180 Yard Low Hurdles', N'TBrown', 1, 22.8, NULL),
    (252, 24, 1, N'180 Yard Low Hurdles', N'Miller', 2, NULL, NULL),
    (253, 24, 1, N'120 Yard High Hurdles', N'Miller', 1, 17.2, NULL),
    (254, 24, 1, N'High Jump', N'PBrown', 3, NULL, NULL),
    (255, 24, 1, N'Pole Vault', N'Hamey', 1, NULL, 114.0),
    (256, 24, 1, N'Long Jump', N'Miller', 3, NULL, NULL),
    (257, 24, 1, N'Discus', N'Funk', 2, NULL, NULL),
    (258, 25, 1, N'120 Yard High Hurdles', N'Miller', 1, 16.4, NULL),
    (259, 25, 1, N'100 Yards', N'Schoenberger', 1, 10.65, NULL),
    (260, 25, 1, N'100 Yards', N'Lance', NULL, 10.8, NULL),
    (261, 25, 1, N'180 Yard Low Hurdles', N'TBrown', NULL, 22.7, NULL),
    (262, 25, 1, N'220 Yards', N'PBrown', NULL, 23.4, NULL),
    (263, 25, 1, N'Shot Put', N'JBenson', NULL, NULL, 562.75),
    (264, 26, 1, N'100 Yards', N'Schoenberger', 2, NULL, NULL),
    (265, 26, 1, N'880 Yards', N'TeBrown', 1, 133.4, NULL),
    (266, 26, 1, N'220 Yards', N'Schoenberger', 2, NULL, NULL),
    (267, 26, 1, N'180 Yard Low Hurdles', N'TBrown', 1, 22.0, NULL),
    (268, 26, 1, N'Shot Put', N'JBenson', 3, NULL, NULL),
    (269, 26, 1, N'Pole Vault', N'Hamey', 3, NULL, NULL);

CREATE TABLE #L (R INT, K NVARCHAR(40) COLLATE Latin1_General_CS_AS);
INSERT #L VALUES
    (5, N'Packard'),
    (5, N'Longsdorf'),
    (5, N'DeVoe'),
    (5, N'Heffelfinger'),
    (13, N'Longsdorf'),
    (13, N'Packard'),
    (13, N'DeVoe'),
    (13, N'Heffelfinger'),
    (25, N'Longsdorf'),
    (25, N'Popovic'),
    (25, N'DeVoe'),
    (25, N'Heffelfinger'),
    (46, N'DeVoe'),
    (46, N'Popovic'),
    (46, N'Longsdorf'),
    (46, N'Heffelfinger'),
    (161, N'Hamey'),
    (161, N'Hoops'),
    (161, N'Washburn'),
    (161, N'TBrown'),
    (230, N'TBrown'),
    (230, N'Miller'),
    (230, N'Lance'),
    (230, N'PBrown'),
    (238, N'DBates'),
    (238, N'Schoenberger'),
    (238, N'Biefelt'),
    (238, N'TBrown'),
    (250, N'TBrown'),
    (250, N'Miller'),
    (250, N'Lance'),
    (250, N'PBrown');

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
    VALUES (c.MeetId, c.SortOrder, c.Publication, c.PublishedOn, c.Page, c.Headline, c.Covers, c.Url, N'Medina County District Library', c.ImagePath, c.ImageWidth, c.ImageHeight);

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
