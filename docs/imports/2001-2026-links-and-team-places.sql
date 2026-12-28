-- Results links and team places for 2001 to 2026, found on MileSplit, baumspage.com, athletic.net and ohsaa.org (December 27, 2026).
-- Adds only what is missing. The one exception is the 2025 Jim Hauser Pirate Relays, whose places were wrong.
-- Every page was opened: Cloverleaf is in it and its marks agree with ours. Safe to run twice.
-- Tied places are saved as the shared place, as the earlier scripts did.
-- PTC (2016 to 2019) has two divisions scored apart; ours is the Metro Division.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @links TABLE (MeetId INT, MeetDate DATE, Url NVARCHAR(300));
INSERT INTO @links VALUES
    (239, '2022-05-12', 'https://oh.milesplit.com/meets/465324'),
    (48, '2016-04-29', 'https://oh.milesplit.com/meets/233337'),
    (134, '2016-04-23', 'https://oh.milesplit.com/meets/232539'),
    (235, '2016-02-06', 'https://oh.milesplit.com/meets/223330'),
    (179, '2015-05-20', 'https://oh.milesplit.com/meets/193863'),
    (222, '2013-05-22', 'https://oh.milesplit.com/meets/146082'),
    (82, '2013-05-18', 'https://oh.milesplit.com/meets/145745'),
    (69, '2013-05-11', 'https://oh.milesplit.com/meets/145270'),
    (180, '2013-04-27', 'https://oh.milesplit.com/meets/143459'),
    (107, '2013-03-10', 'https://oh.milesplit.com/meets/131440'),
    (250, '2013-03-02', 'https://oh.milesplit.com/meets/127648'),
    (77, '2013-02-24', 'https://oh.milesplit.com/meets/131439'),
    (42, '2012-05-23', 'https://oh.milesplit.com/meets/114959'),
    (118, '2012-05-16', 'https://oh.milesplit.com/meets/115003'),
    (223, '2012-05-12', 'https://oh.milesplit.com/meets/118140'),
    (38, '2012-04-21', 'https://oh.milesplit.com/meets/116199'),
    (88, '2012-03-17', 'https://oh.milesplit.com/meets/105699'),
    (30, '2012-02-26', 'https://oh.milesplit.com/meets/105734'),
    (63, '2012-02-05', 'https://oh.milesplit.com/meets/105731'),
    (152, '2011-05-25', 'https://oh.milesplit.com/meets/87564'),
    (18, '2011-05-14', 'https://oh.milesplit.com/meets/94142'),
    (58, '2011-04-23', 'https://oh.milesplit.com/meets/90434'),
    (244, '2011-04-16', 'https://oh.milesplit.com/meets/91883'),
    (257, '2011-03-26', 'https://oh.milesplit.com/meets/82134'),
    (67, '2010-05-15', 'https://oh.milesplit.com/meets/73066'),
    (81, '2010-04-27', 'https://oh.milesplit.com/meets/66074'),
    (128, '2010-04-17', 'https://oh.milesplit.com/meets/69023'),
    (207, '2010-03-27', 'https://oh.milesplit.com/meets/67607'),
    (215, '2009-05-16', 'https://oh.milesplit.com/meets/53442'),
    (52, '2009-04-25', 'https://oh.milesplit.com/meets/52129'),
    (130, '2009-04-08', 'https://www.baumspage.com/track/northwestern/res09.htm'),
    (92, '2009-04-04', 'https://oh.milesplit.com/meets/51095'),
    (262, '2008-05-17', 'https://oh.milesplit.com/meets/37858'),
    (245, '2008-04-26', 'https://oh.milesplit.com/meets/36883'),
    (65, '2008-04-19', 'https://oh.milesplit.com/meets/31453'),
    (303, '2007-06-16', 'https://www.athletic.net/TrackAndField/meet/34214'),
    (266, '2007-05-12', 'https://www.baumspage.com/track/akronsuburban/res07.htm'),
    (155, '2007-04-28', 'https://www.baumspage.com/track/kimberly/res07.htm'),
    (27, '2007-04-21', 'https://www.baumspage.com/track/steele/res07.htm'),
    (79, '2007-03-30', 'https://www.baumspage.com/track/westgeauga/res07.htm'),
    (190, '2006-05-13', 'https://www.baumspage.com/track/akronsuburban/res06.htm'),
    (205, '2006-04-29', 'https://www.baumspage.com/track/kimberly/res06.htm'),
    (163, '2006-04-22', 'https://www.baumspage.com/track/steele/res06.htm'),
    (159, '2005-05-12', 'https://www.baumspage.com/track/akronsuburban/res05.htm'),
    (47, '2004-06-06', 'https://www.ohsaa.org/sports/tf/2004/results04.htm'),
    (268, '2004-05-27', 'https://www.baumspage.com/rtrack/2004/1/results.htm'),
    (231, '2004-05-20', 'https://www.baumspage.com/tf/ne/2004/ncan04.htm'),
    (251, '2003-06-06', 'https://www.ohsaa.org/sports/tf/2003/results03.htm'),
    (156, '2003-05-29', 'https://www.baumspage.com/rtrack/2003/res1.htm'),
    (157, '2003-05-22', 'https://www.baumspage.com/tf/ne/2003/N%20Canton%20Results.htm'),
    (45, '2002-06-07', 'https://www.ohsaa.org/sports/tf/2002/results02.htm'),
    (13, '2002-05-30', 'https://www.baumspage.com/rtrack/2002/index.htm'),
    (333, '2001-06-01', 'https://www.ohsaa.org/sports/tf/2001/results01.htm');

DECLARE @places TABLE (MeetId INT, MeetDate DATE, Gender SMALLINT, Place INT, FieldSize INT, OurScore DECIMAL(7, 2));
INSERT INTO @places VALUES
    (293, '2026-05-02', 2, 11, 12, 23), (293, '2026-05-02', 1, 10, 14, 32),  -- 2026 Nikki Reynolds Invitational: athletic.net 652638
    (289, '2026-04-18', 2, 12, 13, 11), (289, '2026-04-18', 1, 11, 11, 14),  -- 2026 Bay Rocket Invitational: milesplit 690173
    (117, '2024-06-01', 2, 20, 78, 10), (117, '2024-06-01', 1, 47, 83, 5),  -- 2024 OHSAA Division I State Track and Field Championships: milesplit 568366 (both tied)
    (87, '2024-05-24', 2, 12, 39, 23), (87, '2024-05-24', 1, 20, 42, 13),  -- 2024 Division I Regional Track Meet: athletic.net 563783 (both tied)
    (327, '2024-05-04', 1, 22, 24, 6),  -- 2024 Optimist Meet: athletic.net 560701
    (172, '2024-04-06', 2, 4, 13, 66.5), (172, '2024-04-06', 1, 8, 14, 42),  -- 2024 Tom Fasko Medina Relays: milesplit 582665
    (35, '2023-06-03', 2, 52, 72, 3),  -- 2023 OHSAA Division I State Track and Field Championships: athletic.net 516528
    (62, '2023-05-26', 2, 8, 39, 28), (62, '2023-05-26', 1, 19, 44, 13),  -- 2023 Division I Regional Track Meet: milesplit 537703 (both tied)
    (153, '2023-05-19', 2, 6, 13, 71), (153, '2023-05-19', 1, 7, 15, 46),  -- 2023 Division I District Track Meet: milesplit 544353
    (11, '2023-04-15', 2, 4, 15, 66), (11, '2023-04-15', 1, 5, 15, 63),  -- 2023 Cowen Redbird Invitational: milesplit 510383
    (86, '2023-04-08', 2, 3, 14, 75), (86, '2023-04-08', 1, 10, 14, 29),  -- 2023 Tom Fasko Medina Relays: milesplit 520947
    (96, '2023-03-25', 2, 2, 8, 70), (96, '2023-03-25', 1, 4, 8, 53),  -- 2023 Cloverleaf Early Bird Relays: milesplit 530482
    (43, '2022-04-22', 2, 1, 7, 100), (43, '2022-04-22', 1, 1, 7, 93.5),  -- 2022 Green Twilight Relays: athletic.net 470024
    (183, '2019-05-08', 2, 3, 8, 99), (183, '2019-05-08', 1, 3, 8, 91),  -- 2019 PTC Track Championships: milesplit 357828, Metro Division
    (320, '2019-05-06', 2, 5, 8, 53), (320, '2019-05-06', 1, 7, 8, 50),  -- 2019 Smithie Frosh-Soph Invitational: milesplit 359347 (boys tied for last)
    (319, '2019-04-20', 2, 12, 16, 16), (319, '2019-04-20', 1, 7, 15, 45),  -- 2019 Triway Invitational: milesplit 357355
    (317, '2019-04-06', 2, 5, 12, 47.5), (317, '2019-04-06', 1, 3, 12, 67),  -- 2019 New London Relays: milesplit 352490
    (14, '2018-05-09', 2, 4, 8, 90), (14, '2018-05-09', 1, 2, 8, 105),  -- 2018 PTC Track Championships: milesplit 320204, Metro Division (day 2, final scores)
    (316, '2018-04-07', 2, 2, 12, 65), (316, '2018-04-07', 1, 5, 12, 57),  -- 2018 New London Relays: milesplit 311971
    (108, '2017-05-10', 2, 2, 8, 135), (108, '2017-05-10', 1, 6, 8, 51),  -- 2017 PTC Track Championships: milesplit 281480, Metro Division
    (91, '2016-05-28', 2, 2, 36, 54),  -- 2016 Division II Regional Track Meet: milesplit 230903
    (264, '2016-05-18', 2, 1, 13, 147), (264, '2016-05-18', 1, 13, 15, 22),  -- 2016 Division II District Track Meet: athletic.net 284234
    (44, '2016-05-11', 2, 2, 8, 157.33), (44, '2016-05-11', 1, 8, 8, 27),  -- 2016 PTC Track Championships: milesplit 243477, Metro Division (athletic.net says boys 7th; the meet's own sheet says 8th)
    (326, '2016-05-07', 2, 6, 31, 37),  -- 2016 Optimist Meet: milesplit 233374
    (48, '2016-04-29', 2, 2, 10, 88), (48, '2016-04-29', 1, 6, 10, 47),  -- 2016 Orange Relays: milesplit 233337
    (134, '2016-04-23', 2, 2, 17, 90), (134, '2016-04-23', 1, 13, 15, 16),  -- 2016 Triway Invitational: milesplit 232539
    (196, '2016-04-16', 2, 5, 29, 49),  -- 2016 Mansfield Mehock Relays: milesplit 232337
    (179, '2015-05-20', 2, 12, 15, 19),  -- 2015 Division I District Track Meet: milesplit 193863
    (135, '2015-05-15', 2, 6, 8, 67), (135, '2015-05-15', 1, 8, 8, 10),  -- 2015 Suburban League Championships: milesplit 210377
    (104, '2015-04-25', 2, 4, 15, 67), (104, '2015-04-25', 1, 13, 15, 10),  -- 2015 Triway Invitational: milesplit 207118
    (216, '2015-04-16', 2, 1, 8, 140.5), (216, '2015-04-16', 1, 6, 8, 79),  -- 2015 Ontario Relays: milesplit 200678
    (148, '2014-05-28', 2, 28, 36, 5),  -- 2014 Division I Regional Track Meet: milesplit 177085 (tied)
    (22, '2014-05-21', 2, 11, 14, 30), (22, '2014-05-21', 1, 13, 14, 10),  -- 2014 Division I District Track Meet: milesplit 176585
    (169, '2014-05-17', 2, 5, 8, 66), (169, '2014-05-17', 1, 7, 8, 23),  -- 2014 Suburban League Championships: milesplit 176274
    (34, '2013-05-29', 2, 27, 41, 8),  -- 2013 Division I Regional Track Meet: milesplit 138467
    (222, '2013-05-22', 2, 17, 17, 11), (222, '2013-05-22', 1, 14, 16, 9),  -- 2013 Division I District Track Meet: milesplit 146082
    (82, '2013-05-18', 2, 6, 8, 58.33), (82, '2013-05-18', 1, 8, 8, 27),  -- 2013 Suburban League Championships: milesplit 145745
    (69, '2013-05-11', 2, 1, 10, 117), (69, '2013-05-11', 1, 2, 10, 98),  -- 2013 Bob Knoll Invitational: milesplit 145270
    (118, '2012-05-16', 2, 17, 17, 6), (118, '2012-05-16', 1, 12, 16, 24),  -- 2012 Division I District Track Meet: milesplit 115003 (boys tied)
    (223, '2012-05-12', 2, 8, 8, 33), (223, '2012-05-12', 1, 8, 8, 47.5),  -- 2012 Suburban League Championships: milesplit 118140
    (325, '2012-05-05', 1, 33, 39, 2),  -- 2012 Optimist Meet: milesplit 112762
    (38, '2012-04-21', 2, 14, 22, 10), (38, '2012-04-21', 1, 18, 22, 7),  -- 2012 Amherst Comet Relays: milesplit 116199 (boys tied)
    (88, '2012-03-17', 2, 31, 62, 8),  -- 2012 OATCCC Indoor State Championship: milesplit 105699, Division I (tied)
    (152, '2011-05-25', 2, 9, 38, 28), (152, '2011-05-25', 1, 35, 41, 3),  -- 2011 Division I Regional Track Meet: milesplit 87564 (both tied)
    (102, '2011-05-18', 2, 8, 14, 51), (102, '2011-05-18', 1, 13, 14, 17),  -- 2011 Division I District Track Meet: milesplit 94477
    (18, '2011-05-14', 2, 5, 8, 66.5), (18, '2011-05-14', 1, 6, 8, 47),  -- 2011 Suburban League Championships: milesplit 94142
    (323, '2011-05-07', 1, 26, 32, 6),  -- 2011 Optimist Meet: baumspage optimist/res11
    (58, '2011-04-23', 2, 8, 24, 34), (58, '2011-04-23', 1, 22, 24, 3),  -- 2011 Amherst Comet Relays: milesplit 90434, baumspage steele/res11
    (244, '2011-04-16', 2, 1, 9, 167.5), (244, '2011-04-16', 1, 1, 9, 131.5),  -- 2011 Husky Invitational: milesplit 91883
    (257, '2011-03-26', 2, 7, 18, 43), (257, '2011-03-26', 1, 9, 21, 22.5),  -- 2011 Elk Relays: milesplit 82134
    (192, '2010-05-26', 2, 15, 42, 17), (192, '2010-05-26', 1, 30, 41, 4),  -- 2010 Division I Regional Track Meet: milesplit 72205 (boys tied)
    (313, '2010-05-21', 2, 8, 14, 48), (313, '2010-05-21', 1, 12, 15, 11),  -- 2010 Division I District Track Meet: milesplit 72298 (girls tied)
    (67, '2010-05-15', 2, 3, 8, 87), (67, '2010-05-15', 1, 7, 8, 42),  -- 2010 Suburban League Championships: milesplit 73066
    (81, '2010-04-27', 2, 8, 20, 29), (81, '2010-04-27', 1, 22, 22, 2),  -- 2010 Amherst Comet Relays: milesplit 66074
    (128, '2010-04-17', 2, 3, 8, 139), (128, '2010-04-17', 1, 2, 8, 136),  -- 2010 Husky Invitational: milesplit 69023
    (240, '2010-04-03', 2, 5, 16, 61), (240, '2010-04-03', 1, 11, 17, 24),  -- 2010 Kimberly Relays: milesplit 68657
    (207, '2010-03-27', 2, 5, 16, 63.5), (207, '2010-03-27', 1, 9, 17, 29),  -- 2010 Elk Relays: milesplit 67607 (boys tied)
    (219, '2009-05-27', 2, 20, 38, 14), (219, '2009-05-27', 1, 28, 38, 5),  -- 2009 Division I Regional Track Meet: milesplit 53097 (both tied)
    (312, '2009-05-22', 2, 9, 11, 47), (312, '2009-05-22', 1, 12, 14, 27),  -- 2009 Division I District Track Meet: milesplit 53903
    (215, '2009-05-16', 2, 4, 8, 80), (215, '2009-05-16', 1, 6, 8, 53),  -- 2009 Suburban League Championships: milesplit 53442
    (52, '2009-04-25', 2, 7, 23, 38), (52, '2009-04-25', 1, 14, 24, 19),  -- 2009 Amherst Comet Relays: milesplit 52129
    (324, '2009-04-17', 1, 39, 47, 2),  -- 2009 Mansfield Mehock Relays: athletic.net 444526
    (130, '2009-04-08', 2, 1, 8, 167.5), (130, '2009-04-08', 1, 1, 8, 190),  -- 2009 Husky Invitational: baumspage northwestern/res09
    (92, '2009-04-04', 2, 1, 5, 120), (92, '2009-04-04', 1, 3, 10, NULL),  -- 2009 Kimberly Relays: milesplit 51095 (boys score left out: 86 there, 83 on baumspage, same place)
    (311, '2008-05-23', 2, 8, 13, 39.5), (311, '2008-05-23', 1, 12, 14, 14),  -- 2008 Division I District Track Meet: baumspage tf/ne/2008/ncanton/res08
    (262, '2008-05-17', 2, 7, 8, 60.5), (262, '2008-05-17', 1, 7, 8, 35),  -- 2008 Suburban League Championships: milesplit 37858
    (245, '2008-04-26', 2, 17, 21, 9), (245, '2008-04-26', 1, 17, 21, 8),  -- 2008 Amherst Comet Relays: milesplit 36883 (boys tied)
    (65, '2008-04-19', 2, 1, 8, 181), (65, '2008-04-19', 1, 1, 8, 162),  -- 2008 Husky Invitational: milesplit 31453
    (322, '2008-04-04', 2, 4, 8, 64), (322, '2008-04-04', 1, 4, 8, 43),  -- 2008 Wolverine Invitational: baumspage westgeauga/res08
    (302, '2007-05-26', 2, 21, 41, 9),  -- 2007 Division I Regional Track Meet: athletic.net 658767
    (301, '2007-05-18', 2, 8, 14, 33), (301, '2007-05-18', 1, 11, 14, 17),  -- 2007 Division I District Track Meet: baumspage tf/ne/2007/ncanton/res07
    (266, '2007-05-12', 2, 5, 8, 73), (266, '2007-05-12', 1, 5, 8, 57.5),  -- 2007 Suburban League Championships: baumspage akronsuburban/res07
    (155, '2007-04-28', 2, 9, 13, 34), (155, '2007-04-28', 1, 5, 10, 56),  -- 2007 Kimberly Relays: baumspage kimberly/res07
    (27, '2007-04-21', 2, 5, 23, 41), (27, '2007-04-21', 1, 11, 23, 22),  -- 2007 Amherst Comet Relays: baumspage steele/res07
    (321, '2007-04-14', 2, 1, 8, 85), (321, '2007-04-14', 1, 1, 8, 78),  -- 2007 Husky Invitational: baumspage northwestern/res07
    (79, '2007-03-30', 2, 1, 8, 91), (79, '2007-03-30', 1, 1, 8, 96),  -- 2007 Wolverine Invitational: baumspage westgeauga/res07
    (310, '2006-05-19', 2, 6, 16, 36), (310, '2006-05-19', 1, 11, 13, 8),  -- 2006 Division I District Track Meet: baumspage tf/ne/2006/ncanton/res06
    (190, '2006-05-13', 2, 6, 8, 70), (190, '2006-05-13', 1, 7, 8, 30.5),  -- 2006 Suburban League Championships: baumspage akronsuburban/res06
    (205, '2006-04-29', 2, 8, 18, 35), (205, '2006-04-29', 1, 10, 15, 27),  -- 2006 Kimberly Relays: baumspage kimberly/res06 (boys tied)
    (163, '2006-04-22', 2, 10, 18, 35.5), (163, '2006-04-22', 1, 13, 20, 24),  -- 2006 Amherst Comet Relays: baumspage steele/res06 (boys tied)
    (9, '2005-05-26', 2, 25, 37, 9), (9, '2005-05-26', 1, 16, 44, 15),  -- 2005 Division I Regional Track Meet: baumspage rtrack/2005/1 (boys tied)
    (309, '2005-05-21', 2, 9, 16, 31.75), (309, '2005-05-21', 1, 9, 14, 28.5),  -- 2005 Division I District Track Meet: baumspage tf/ne/2005/ncanton/res05
    (159, '2005-05-12', 2, 4, 8, 84.75), (159, '2005-05-12', 1, 4, 8, 68),  -- 2005 Suburban League Championships: baumspage akronsuburban/res05
    (268, '2004-05-27', 2, 20, 36, 10.5), (268, '2004-05-27', 1, 11, 43, 18),  -- 2004 Division I Regional Track Meet: baumspage rtrack/2004/1 (boys tied)
    (231, '2004-05-20', 2, 8, 14, 30.5), (231, '2004-05-20', 1, 8, 15, 42),  -- 2004 Division I District Track Meet: baumspage tf/ne/2004/ncan04
    (156, '2003-05-29', 2, 25, 35, 6), (156, '2003-05-29', 1, 25, 46, 8),  -- 2003 Division I Regional Track Meet: baumspage rtrack/2003 (both tied)
    (157, '2003-05-22', 2, 8, 14, 37.5), (157, '2003-05-22', 1, 6, 15, 42.66),  -- 2003 Division I District Track Meet: baumspage tf/ne/2003
    (13, '2002-05-30', 2, 35, 39, 3), (13, '2002-05-30', 1, 22, 39, 10);  -- 2002 Division I Regional Track Meet: baumspage rtrack/2002 (both tied)

IF EXISTS (SELECT 1 FROM (SELECT MeetId, MeetDate FROM @places UNION SELECT MeetId, MeetDate FROM @links) v
           LEFT JOIN Meets m ON m.Id = v.MeetId AND CAST(m.Date AS date) = v.MeetDate WHERE m.Id IS NULL)
    THROW 50000, 'A meet id does not have the expected date. Nothing was saved.', 1;

UPDATE m SET OfficialResultsUrl = l.Url
FROM Meets m JOIN @links l ON l.MeetId = m.Id
WHERE m.OfficialResultsUrl IS NULL;
SELECT @@ROWCOUNT AS LinksAdded;

INSERT INTO MeetTeamResults (MeetId, Gender, OurScore, Place, FieldSize)
SELECT v.MeetId, v.Gender, v.OurScore, v.Place, v.FieldSize
FROM @places v
WHERE NOT EXISTS (SELECT 1 FROM MeetTeamResults r WHERE r.MeetId = v.MeetId AND r.Gender = v.Gender AND r.Deleted = 0);
SELECT @@ROWCOUNT AS PlacesAdded;

-- 2025 Jim Hauser Pirate Relays (milesplit 642009): both teams were 4th of 8. We had boys 6th and girls 7th, with no scores.
UPDATE MeetTeamResults SET Place = 4, OurScore = 82.5, DateUpdated = SYSUTCDATETIME()
WHERE MeetId = 72 AND Gender = 1 AND Place = 6 AND FieldSize = 8 AND OurScore IS NULL AND Deleted = 0;
SELECT @@ROWCOUNT AS PirateBoysFixed;
UPDATE MeetTeamResults SET Place = 4, OurScore = 85, DateUpdated = SYSUTCDATETIME()
WHERE MeetId = 72 AND Gender = 2 AND Place = 7 AND FieldSize = 8 AND OurScore IS NULL AND Deleted = 0;
SELECT @@ROWCOUNT AS PirateGirlsFixed;

COMMIT;

SELECT m.Id, m.Name, r.Gender, r.Place, r.FieldSize, r.OurScore
FROM MeetTeamResults r JOIN Meets m ON m.Id = r.MeetId
WHERE r.Deleted = 0 AND (m.Id = 72 OR EXISTS (SELECT 1 FROM @places v WHERE v.MeetId = r.MeetId AND v.Gender = r.Gender))
ORDER BY m.Date DESC, r.Gender;
