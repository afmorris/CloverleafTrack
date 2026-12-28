-- Corrects 183 times that lost the zero after the point: 17.08 on the results page was saved as 17.80 (approved by Tony, December 27, 2026).
-- The list with its evidence is docs/lost-zero-times.md. The old value is the sixth column, so every change can be undone.
-- One is not a lost zero only: Kelani Nuckols, 2012 District 300M Hurdles, had her prelim (48.05, saved as 48.50); her final was 46.29.
-- Each row is found by meet, event, athlete and old time, and must match exactly one result. Safe to run twice.
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @t TABLE (D DATE, Meet NVARCHAR(200), Gender SMALLINT, EventName NVARCHAR(100), Last NVARCHAR(100) NULL, OldT FLOAT, NewT FLOAT);
INSERT INTO @t VALUES
    ('2003-05-29', N'2003 Division I Regional Track Meet', 2, '800M', N'Hewit', 138.4, 138.04),
    ('2004-05-20', N'2004 Division I District Track Meet', 1, '3200M', N'Hutson', 597.2, 597.02),
    ('2004-05-27', N'2004 Division I Regional Track Meet', 1, '300M Hurdles', N'Beebe', 39.2, 39.02),
    ('2005-05-12', N'2005 Suburban League Championships', 1, '110M Hurdles', N'Beebe', 15.2, 15.02),
    ('2005-05-12', N'2005 Suburban League Championships', 1, '200M', N'Hill', 25.8, 25.08),
    ('2005-05-12', N'2005 Suburban League Championships', 2, '100M', N'Goodrow', 14.8, 14.08),
    ('2006-04-22', N'2006 Amherst Comet Relays', 1, '4x800M Relay', NULL, 505.3, 505.03),  -- Bates / Hill / Troike / Walkup
    ('2006-04-22', N'2006 Amherst Comet Relays', 2, '100M', N'O''Rourke', 14.9, 14.09),
    ('2006-04-29', N'2006 Kimberly Relays', 1, '110M Hurdles', N'Drake', 16.5, 16.05),
    ('2006-04-29', N'2006 Kimberly Relays', 1, '800M', N'Walkup', 123.9, 123.09),
    ('2006-04-29', N'2006 Kimberly Relays', 2, '800M', N'Hewit', 147.6, 147.06),
    ('2006-05-13', N'2006 Suburban League Championships', 1, '200M', N'Neal', 24.4, 24.04),
    ('2006-05-13', N'2006 Suburban League Championships', 2, '100M', N'Porter', 15.4, 15.04),
    ('2006-05-13', N'2006 Suburban League Championships', 2, '100M Hurdles', N'Rupp', 16.7, 16.07),
    ('2006-05-13', N'2006 Suburban League Championships', 2, '4x400M Relay', NULL, 255.4, 255.04),  -- Foster / Hewit / Rupp / Santelmann
    ('2007-03-30', N'2007 Wolverine Invitational', 1, '200M', N'Roberts', 23.9, 23.09),
    ('2007-03-30', N'2007 Wolverine Invitational', 2, '200M', N'Pekar', 28.2, 28.02),
    ('2007-03-30', N'2007 Wolverine Invitational', 2, '400M', N'Walkley', 67.5, 67.05),
    ('2007-04-21', N'2007 Amherst Comet Relays', 1, '100M', N'Roberts', 12.7, 12.07),
    ('2007-04-21', N'2007 Amherst Comet Relays', 1, '1600M', N'Walkup', 304.4, 304.04),
    ('2007-04-21', N'2007 Amherst Comet Relays', 1, '3200M', N'Nehrenz', 678.9, 678.09),
    ('2007-04-21', N'2007 Amherst Comet Relays', 1, '4x1600M Relay', NULL, 1205.6, 1205.06),  -- Luppino / Nehrenz / Troike / Walkup
    ('2007-04-21', N'2007 Amherst Comet Relays', 2, '100M Hurdles', N'Rupp', 17.8, 17.08),
    ('2007-04-21', N'2007 Amherst Comet Relays', 2, '800M Sprint Medley', NULL, 117.4, 117.04),  -- Kilkenny / O'Rourke / Pekar / Santelmann
    ('2007-05-12', N'2007 Suburban League Championships', 1, '4x400M Relay', NULL, 223.7, 223.07),  -- Hill / Morrison / Riggs / Troike
    ('2008-04-19', N'2008 Husky Invitational', 1, '4x400M Relay', NULL, 218.1, 218.01),  -- Chidsey / Hill / Luppino / Riggs
    ('2008-04-19', N'2008 Husky Invitational', 2, '100M Hurdles', N'Siegler', 19.2, 19.02),
    ('2008-04-19', N'2008 Husky Invitational', 2, '4x400M Relay', NULL, 261.7, 261.07),  -- Geissman / Kilkenny / Luppino / Pekar
    ('2008-04-26', N'2008 Amherst Comet Relays', 2, '100M', N'Arnold', 14.6, 14.06),
    ('2008-04-26', N'2008 Amherst Comet Relays', 2, '4x1600M Relay', NULL, 1437.8, 1437.08),  -- Geissman / Luppino / Stahnke / Woodhall
    ('2008-05-17', N'2008 Suburban League Championships', 1, '4x200M Relay', NULL, 94.3, 94.03),  -- Ellis / Hemming / Livingood / Weir
    ('2008-05-17', N'2008 Suburban League Championships', 2, '200M', N'Gokey', 29.7, 29.07),
    ('2008-05-17', N'2008 Suburban League Championships', 2, '300M Hurdles', N'Foster', 49.3, 49.03),
    ('2008-05-17', N'2008 Suburban League Championships', 2, '800M', N'Geissman', 152.5, 152.05),
    ('2009-04-08', N'2009 Husky Invitational', 1, '3200M', N'Nehrenz', 648.3, 648.03),
    ('2009-04-08', N'2009 Husky Invitational', 2, '3200M', N'Kalain', 843.6, 843.06),
    ('2009-04-08', N'2009 Husky Invitational', 2, '400M', N'Rybacki', 66.5, 66.05),
    ('2009-04-25', N'2009 Amherst Comet Relays', 1, '3200M', N'Nehrenz', 636.1, 636.01),
    ('2009-05-16', N'2009 Suburban League Championships', 1, '110M Hurdles', N'Jarrett', 18.8, 18.08),
    ('2009-05-16', N'2009 Suburban League Championships', 1, '400M', N'Illig', 55.5, 55.05),
    ('2009-05-16', N'2009 Suburban League Championships', 2, '100M Hurdles', N'Rybacki', 16.7, 16.07),
    ('2009-05-16', N'2009 Suburban League Championships', 2, '100M Hurdles', N'Siegler', 18.5, 18.05),
    ('2010-03-27', N'2010 Elk Relays', 2, '4x200M Relay', NULL, 116.8, 116.08),  -- Dean / Detwiler / Elswick / Shaffer
    ('2010-04-27', N'2010 Amherst Comet Relays', 1, '100M', N'Boltz', 12.7, 12.07),
    ('2010-04-27', N'2010 Amherst Comet Relays', 1, '110M Hurdles', N'Sideris', 17.8, 17.08),
    ('2010-04-27', N'2010 Amherst Comet Relays', 1, '300M Hurdles', N'Daubenmire', 43.9, 43.09),
    ('2010-05-15', N'2010 Suburban League Championships', 1, '100M', N'Hemperly', 12.5, 12.05),
    ('2010-05-15', N'2010 Suburban League Championships', 1, '300M Hurdles', N'Sideris', 50.9, 50.09),
    ('2010-05-15', N'2010 Suburban League Championships', 1, '400M', N'Laux', 61.2, 61.02),
    ('2010-05-15', N'2010 Suburban League Championships', 1, '4x800M Relay', NULL, 532.4, 532.04),  -- Bruening / Connor / Luppino / Hissong
    ('2010-05-15', N'2010 Suburban League Championships', 2, '200M', N'Elswick', 29.9, 29.09),
    ('2010-05-15', N'2010 Suburban League Championships', 2, '200M', N'McDermott', 30.1, 30.01),
    ('2010-05-15', N'2010 Suburban League Championships', 2, '800M', N'McGraw', 159.4, 159.04),
    ('2010-05-26', N'2010 Division I Regional Track Meet', 2, '100M Hurdles', N'Rybacki', 16.9, 16.09),
    ('2011-03-26', N'2011 Elk Relays', 1, '4x300M Shuttle Hurdles', NULL, 193.1, 193.01),  -- Hearn / Laux / Miglich / Vondriska
    ('2011-03-26', N'2011 Elk Relays', 2, '4x100M Shuttle Hurdles', NULL, 71.1, 71.01),  -- Dean / Foster / Nuckols / Siegler
    ('2011-04-16', N'2011 Husky Invitational', 1, '1600M', N'Hissong', 311.5, 311.05),
    ('2011-04-16', N'2011 Husky Invitational', 2, '400M', N'Eyring', 68.8, 68.08),
    ('2011-04-16', N'2011 Husky Invitational', 2, '4x400M Relay', NULL, 263.3, 263.03),  -- Elswick / Eyring / Nuckols / Shaffer
    ('2011-04-23', N'2011 Amherst Comet Relays', 2, '100M', N'Detwiler', 13.9, 13.09),
    ('2011-04-23', N'2011 Amherst Comet Relays', 2, '4x800M Relay', NULL, 702.4, 702.04),  -- Casey / Donnelly / Hollopeter / Huff
    ('2011-05-14', N'2011 Suburban League Championships', 1, '400M', N'Ellis', 55.8, 55.08),
    ('2011-05-14', N'2011 Suburban League Championships', 2, '100M', N'Dean', 14.3, 14.03),
    ('2011-05-18', N'2011 Division I District Track Meet', 1, '400M', N'Weir', 53.4, 53.04),
    ('2012-04-21', N'2012 Amherst Comet Relays', 1, '100M', N'Miglich', 12.8, 12.08),
    ('2012-05-12', N'2012 Suburban League Championships', 1, '110M Hurdles', N'Hearn', 18.3, 18.03),
    ('2012-05-12', N'2012 Suburban League Championships', 1, '1600M', N'Talabac', 290.8, 290.08),
    ('2012-05-12', N'2012 Suburban League Championships', 1, '200M', N'Beadnell', 29.5, 29.05),
    ('2012-05-12', N'2012 Suburban League Championships', 1, '300M Hurdles', N'Laux', 45.1, 45.01),
    ('2012-05-12', N'2012 Suburban League Championships', 1, '800M', N'Jarrett', 138.1, 138.01),
    ('2012-05-12', N'2012 Suburban League Championships', 2, '200M', N'Detwiler', 28.9, 28.09),
    ('2012-05-16', N'2012 Division I District Track Meet', 2, '300M Hurdles', N'Nuckols', 48.5, 46.29),
    ('2013-04-27', N'2013 Amherst Comet Relays', 1, '3200M', N'Jarrett', 627.6, 627.06),
    ('2013-05-11', N'2013 Bob Knoll Invitational', 1, '1600M', N'Jarrett', 290.9, 290.09),
    ('2013-05-11', N'2013 Bob Knoll Invitational', 2, '4x200M Relay', NULL, 125.6, 125.06),  -- Andrews / Honingman / Meckley / Rivera
    ('2013-05-18', N'2013 Suburban League Championships', 1, '1600M', N'Egner', 331.7, 331.07),
    ('2013-05-18', N'2013 Suburban League Championships', 1, '800M', N'Laux', 126.8, 126.08),
    ('2013-05-18', N'2013 Suburban League Championships', 2, '300M Hurdles', N'Sommers', 56.8, 56.08),
    ('2014-05-17', N'2014 Suburban League Championships', 2, '300M Hurdles', N'Brandt', 51.5, 51.05),
    ('2014-05-17', N'2014 Suburban League Championships', 2, '4x400M Relay', NULL, 249.2, 249.02),  -- Swain / Gutschow / Hamilton / Freeland
    ('2014-05-21', N'2014 Division I District Track Meet', 1, '4x100M Relay', NULL, 47.9, 47.09),  -- Powell / Reinhart / Rivera / Witmer
    ('2014-05-21', N'2014 Division I District Track Meet', 2, '1600M', N'Jeziorski', 362.2, 362.02),
    ('2014-05-21', N'2014 Division I District Track Meet', 2, '1600M', N'Rivera', 332.3, 332.03),
    ('2014-05-21', N'2014 Division I District Track Meet', 2, '3200M', N'Winnicki', 784.2, 784.02),
    ('2015-04-16', N'2015 Ontario Relays', 1, '3200M', N'Jarrett', 654.9, 654.09),
    ('2015-04-16', N'2015 Ontario Relays', 2, '4x100M Shuttle Hurdles', NULL, 72.7, 72.07),  -- Andrews / Grabowski / Malena / Ross
    ('2015-04-25', N'2015 Triway Invitational', 1, '110M Hurdles', N'Surrarrer', 19.8, 19.08),
    ('2015-04-25', N'2015 Triway Invitational', 1, '800M', N'Haschak', 138.7, 138.07),
    ('2015-04-25', N'2015 Triway Invitational', 1, '800M', N'Martin', 137.7, 137.07),
    ('2015-04-25', N'2015 Triway Invitational', 2, '1600M', N'Rivera', 352.4, 352.04),
    ('2015-04-25', N'2015 Triway Invitational', 2, '200M', N'Swain', 29.7, 29.07),
    ('2015-04-25', N'2015 Triway Invitational', 2, '3200M', N'Winnicki', 783.4, 783.04),
    ('2015-04-25', N'2015 Triway Invitational', 2, '4x200M Relay', NULL, 115.3, 115.03),  -- Frank / Miller / Napholz / Swain
    ('2015-04-25', N'2015 Triway Invitational', 2, '800M', N'Jeziorski', 153.3, 153.03),
    ('2015-05-15', N'2015 Suburban League Championships', 1, '200M', N'Powell', 24.7, 24.07),
    ('2015-05-15', N'2015 Suburban League Championships', 2, '4x400M Relay', NULL, 247.6, 247.06),  -- Frank / Freeland / Hamilton / Swain
    ('2015-05-20', N'2015 Division I District Track Meet', 1, '3200M', N'Egner', 644.6, 644.06),
    ('2015-05-20', N'2015 Division I District Track Meet', 2, '100M', N'Grabowski', 18.1, 18.01),
    ('2015-05-20', N'2015 Division I District Track Meet', 2, '400M', N'Swain', 60.5, 60.05),
    ('2015-05-20', N'2015 Division I District Track Meet', 2, '4x800M Relay', NULL, 576.6, 576.06),  -- Freeland / Hamilton / Rivera / Swain
    ('2016-04-16', N'2016 Mansfield Mehock Relays', 2, '400M', N'Winnicki', 66.2, 66.02),
    ('2016-04-23', N'2016 Triway Invitational', 1, '3200M', N'West', 690.4, 690.04),
    ('2016-04-23', N'2016 Triway Invitational', 2, '100M', N'Wilson', 14.2, 14.02),
    ('2016-04-23', N'2016 Triway Invitational', 2, '100M Hurdles', N'Richmond', 20.1, 20.01),
    ('2016-04-23', N'2016 Triway Invitational', 2, '300M Hurdles', N'Combs', 58.4, 58.04),
    ('2016-04-29', N'2016 Orange Relays', 1, '4x1600M Relay', NULL, 1270.7, 1270.07),  -- Bailey / Nespeca / Ortega / Stepp
    ('2016-04-29', N'2016 Orange Relays', 2, '4x1600M Relay', NULL, 1429.3, 1429.03),  -- Freeland / Malena / Nagel / Rivera
    ('2016-05-11', N'2016 PTC Track Championships', 2, '4x800M Relay', NULL, 568.9, 568.09),  -- Rivera / Kurtz / Oliver / Freeland
    ('2016-05-11', N'2016 PTC Track Championships', 2, '800M', N'Oliver', 143.9, 143.09),
    ('2016-05-18', N'2016 Division II District Track Meet', 2, '100M Hurdles', N'Richmond', 19.6, 19.06),
    ('2016-05-18', N'2016 Division II District Track Meet', 2, '400M', N'Frank', 62.9, 62.09),
    ('2017-02-04', N'2017 Oberlin College Grand Prix Series #3', 1, '200M', N'Wilker', 31.8, 31.08),
    ('2017-02-04', N'2017 Oberlin College Grand Prix Series #3', 1, '60M', N'Wilker', 9.6, 9.06),
    ('2017-04-28', N'2017 Orange Relays', 1, '4x200M Relay', NULL, 104.4, 104.04),  -- McNeal / Stoehr / Stoner / Tober
    ('2017-04-28', N'2017 Orange Relays', 2, '4x100M Relay', NULL, 53.3, 53.03),  -- Boltz / Cornett / Keener / Wilson
    ('2017-05-10', N'2017 PTC Track Championships', 1, '4x200M Relay', NULL, 96.6, 96.06),  -- Oren / Scheck / Munchick / Curtis
    ('2018-02-03', N'2018 Oberlin College Grand Prix Series #3', 1, '800M', N'Szklarz', 159.4, 159.04),
    ('2018-02-03', N'2018 Oberlin College Grand Prix Series #3', 2, '200M', N'Keener', 29.2, 29.02),
    ('2018-04-27', N'2018 Orange Relays', 2, '800M Sprint Medley', NULL, 118.5, 118.05),  -- Boltz / Hansen / Keener / Kurtz
    ('2018-05-09', N'2018 PTC Track Championships', 2, '4x400M Relay', NULL, 274.4, 274.04),  -- Freeland / Kurtz / Oliver / Wells
    ('2018-05-17', N'2018 Division II District Track Meet', 1, '1600M', N'West', 313.2, 313.02),
    ('2018-05-17', N'2018 Division II District Track Meet', 1, '4x200M Relay', NULL, 99.4, 99.04),  -- Holliday / Lormeau / Curtis / Haynes
    ('2018-05-17', N'2018 Division II District Track Meet', 1, '4x800M Relay', NULL, 511.3, 511.03),  -- Gucker / Holliday / Lormeau / Vaughan
    ('2018-05-17', N'2018 Division II District Track Meet', 2, '100M', N'Keener', 13.9, 13.09),
    ('2018-05-17', N'2018 Division II District Track Meet', 2, '3200M', N'Naples', 838.1, 838.01),
    ('2018-05-17', N'2018 Division II District Track Meet', 2, '4x800M Relay', NULL, 624.9, 624.09),  -- Oliver / Kurtz / Freeland / Porras
    ('2019-02-02', N'2019 Oberlin College High School Meet #3', 1, '1600M', N'Gucker', 328.9, 328.09),
    ('2019-02-02', N'2019 Oberlin College High School Meet #3', 1, '60M', N'Burkey', 8.1, 8.01),
    ('2019-02-02', N'2019 Oberlin College High School Meet #3', 2, '400M', N'Munchick', 68.9, 68.09),
    ('2019-04-27', N'2019 Nikki Reynolds Invitational', 1, '110M Hurdles', N'Farnham', 20.4, 20.04),
    ('2019-04-27', N'2019 Nikki Reynolds Invitational', 1, '400M', N'Gynn', 59.7, 59.07),
    ('2019-04-27', N'2019 Nikki Reynolds Invitational', 1, '4x100M Relay', NULL, 49.5, 49.05),  -- Gibson / Rivera / Swain / Yuravak
    ('2019-05-08', N'2019 PTC Track Championships', 1, '200M', N'Wilson', 23.8, 23.08),
    ('2019-05-08', N'2019 PTC Track Championships', 1, '3200M', N'Chudzinski', 647.9, 647.09),
    ('2019-05-08', N'2019 PTC Track Championships', 1, '4x200M Relay', NULL, 97.5, 97.05),  -- Ebaugh / Stepp / Wilson / Yuravak
    ('2021-01-30', N'2021 SPIRE Ohio Championship Preview Meet', 1, '200M', N'Wilson', 24.8, 24.08),
    ('2021-02-20', N'2021 Youngstown State Open/High School Meet #4', 1, '200M', N'Wilson', 24.1, 24.01),
    ('2021-02-20', N'2021 Youngstown State Open/High School Meet #4', 2, '4x800M Relay', NULL, 684.1, 684.01),  -- Jensch / Munchick / Porras / Yagersz
    ('2021-05-01', N'2021 Nikki Reynolds Invitational', 1, '1600M', N'Stallings', 302.3, 302.03),
    ('2021-05-01', N'2021 Nikki Reynolds Invitational', 2, '100M Hurdles', N'Bailey', 18.6, 18.06),
    ('2021-05-10', N'2021 Smithie Frosh-Soph Invitational', 1, '1600M', N'Naples', 311.9, 311.09),
    ('2021-05-10', N'2021 Smithie Frosh-Soph Invitational', 1, '3200M', N'Vaughn', 753.7, 753.07),
    ('2022-02-19', N'2022 Akron Rubber City HS Open', 2, '3200M', N'Stoner', 698.7, 698.07),
    ('2022-03-26', N'2022 Cloverleaf Early Bird Relays', 2, '800M Sprint Medley', NULL, 129.2, 129.02),  -- Cavey / Cavey / Gibson / Petrocci
    ('2022-04-22', N'2022 Green Twilight Relays', 1, '800M Sprint Medley', NULL, 102.7, 102.07),  -- Bittaker / Jerome / Kemp / Hamilton
    ('2022-04-22', N'2022 Green Twilight Relays', 2, '4K Distance Medley', NULL, 892.3, 892.03),  -- Barnett / Izzo / Monhemius / Yagersz
    ('2022-05-12', N'2022 Metro Athletic Conference Championships', 1, '1600M', N'Malena', 273.4, 273.04),
    ('2022-05-12', N'2022 Metro Athletic Conference Championships', 1, '400M', N'Stallings', 54.4, 54.04),
    ('2023-02-04', N'2023 Oberlin College High School Meet #3', 1, '200M', N'Young', 27.6, 27.06),
    ('2023-02-04', N'2023 Oberlin College High School Meet #3', 1, '60M Hurdles', N'Young', 10.3, 10.03),
    ('2023-02-04', N'2023 Oberlin College High School Meet #3', 2, '60M', N'Barnett', 9.8, 9.08),
    ('2023-04-04', N'2023 Ravenna-Streetsboro Double Dual', 1, '200M', N'Medina', 25.2, 25.02),
    ('2023-04-04', N'2023 Ravenna-Streetsboro Double Dual', 1, '400M', N'Miller', 58.2, 58.02),
    ('2023-04-04', N'2023 Ravenna-Streetsboro Double Dual', 2, '100M Hurdles', N'Strasser', 19.9, 19.09),
    ('2023-04-04', N'2023 Ravenna-Streetsboro Double Dual', 2, '1600M', N'Stoner', 349.3, 349.03),
    ('2023-04-04', N'2023 Ravenna-Streetsboro Double Dual', 2, '200M', N'Bohan', 32.1, 32.01),
    ('2023-04-04', N'2023 Ravenna-Streetsboro Double Dual', 2, '200M', N'Gibson', 30.6, 30.06),
    ('2023-04-04', N'2023 Ravenna-Streetsboro Double Dual', 2, '300M Hurdles', N'Goldsberry', 64.5, 64.05),
    ('2023-04-04', N'2023 Ravenna-Streetsboro Double Dual', 2, '4x100M Relay', NULL, 58.5, 58.05),  -- Beers / Houk / Petrocci / Strasser
    ('2023-04-04', N'2023 Ravenna-Streetsboro Double Dual', 2, '4x400M Relay', NULL, 265.3, 265.03),  -- Barnett / Malikowski / Armogida / Cavey
    ('2023-04-08', N'2023 Tom Fasko Medina Relays', 1, '200M', N'Himes', 25.2, 25.02),
    ('2023-04-08', N'2023 Tom Fasko Medina Relays', 2, '4x1600M Relay', NULL, 1379.3, 1379.03),  -- Hibler / Snyder / Stoner / Yagersz
    ('2023-05-08', N'2023 Stars of Track and Field', 1, '110M Hurdles', N'Hankins', 19.3, 19.03),
    ('2023-05-08', N'2023 Stars of Track and Field', 1, '1600M', N'Bowman', 314.5, 314.05),
    ('2023-05-08', N'2023 Stars of Track and Field', 1, '200M', N'Randall', 27.7, 27.07),
    ('2023-05-08', N'2023 Stars of Track and Field', 1, '400M', N'Brode', 62.1, 62.01),
    ('2023-05-08', N'2023 Stars of Track and Field', 1, '800M', N'Mencke', 142.9, 142.09),
    ('2023-05-08', N'2023 Stars of Track and Field', 2, '1600M', N'Gucker', 350.7, 350.07),
    ('2023-05-08', N'2023 Stars of Track and Field', 2, '1600M', N'Izzo', 371.3, 371.03),
    ('2023-05-08', N'2023 Stars of Track and Field', 2, '200M', N'Evans', 33.6, 33.06),
    ('2023-05-08', N'2023 Stars of Track and Field', 2, '400M', N'Jensch', 66.8, 66.08),
    ('2023-05-11', N'2023 Metro Athletic Conference Championships', 1, '3200M', N'Neville', 646.9, 646.09),
    ('2023-05-11', N'2023 Metro Athletic Conference Championships', 1, '400M', N'Jerome', 54.7, 54.07),
    ('2023-05-11', N'2023 Metro Athletic Conference Championships', 1, '4x800M Relay', NULL, 488.7, 488.07),  -- Stallings / Herdman / Myers / Gucker
    ('2023-05-11', N'2023 Metro Athletic Conference Championships', 1, '800M', N'Herdman', 116.8, 116.08),
    ('2023-05-11', N'2023 Metro Athletic Conference Championships', 2, '100M', N'Kelly', 13.8, 13.08),
    ('2023-05-11', N'2023 Metro Athletic Conference Championships', 2, '200M', N'Evans', 26.7, 26.07),
    ('2023-05-19', N'2023 Division I District Track Meet', 1, '800M', N'Herdman', 115.8, 115.08),
    ('2023-05-19', N'2023 Division I District Track Meet', 1, '800M', N'Stallings', 122.8, 122.08),
    ('2023-05-19', N'2023 Division I District Track Meet', 2, '100M', N'Kelly', 13.1, 13.01),
    ('2023-05-19', N'2023 Division I District Track Meet', 2, '200M', N'Evans', 26.5, 26.05),
    ('2023-05-19', N'2023 Division I District Track Meet', 2, '3200M', N'Snyder', 736.7, 736.07),
    ('2023-05-19', N'2023 Division I District Track Meet', 2, '3200M', N'Stoner', 697.7, 697.07);

DECLARE @m TABLE (PerformanceId INT, OldT FLOAT, NewT FLOAT, Cur FLOAT);
INSERT INTO @m
SELECT p.Id, t.OldT, t.NewT, p.TimeSeconds
FROM @t t
JOIN Meets m ON CAST(m.Date AS date) = t.D AND LTRIM(RTRIM(REPLACE(m.Name, CHAR(9), ''))) = t.Meet
JOIN Events e ON e.Name = t.EventName AND e.Gender = t.Gender AND e.Environment = m.Environment
JOIN Performances p ON p.MeetId = m.Id AND p.EventId = e.Id AND (ABS(p.TimeSeconds - t.OldT) < 0.005 OR ABS(p.TimeSeconds - t.NewT) < 0.005)
LEFT JOIN Athletes a ON a.Id = p.AthleteId
WHERE (t.Last IS NULL AND p.AthleteId IS NULL) OR a.LastName = t.Last;
IF (SELECT COUNT(*) FROM @m) <> 183 OR (SELECT COUNT(DISTINCT PerformanceId) FROM @m) <> 183
    THROW 50000, 'A result was not found exactly once. Nothing was saved.', 1;

-- The same wrong time in a prelim or final row.
UPDATE r SET TimeSeconds = m.NewT
FROM PerformanceRounds r JOIN @m m ON m.PerformanceId = r.PerformanceId
WHERE ABS(r.TimeSeconds - m.OldT) < 0.005;
SELECT @@ROWCOUNT AS RoundsFixed;

UPDATE p SET TimeSeconds = m.NewT
FROM Performances p JOIN @m m ON m.PerformanceId = p.Id
WHERE ABS(p.TimeSeconds - m.OldT) < 0.005;
SELECT @@ROWCOUNT AS TimesFixed;

EXEC sp_RebuildLeaderboards;
COMMIT;

SELECT COUNT(*) AS NowCorrect FROM @m m JOIN Performances p ON p.Id = m.PerformanceId AND ABS(p.TimeSeconds - m.NewT) < 0.005;
SELECT COUNT(*) AS BestIsNotFastestRound FROM @m m JOIN Performances p ON p.Id = m.PerformanceId
WHERE p.TimeSeconds > (SELECT MIN(r.TimeSeconds) FROM PerformanceRounds r WHERE r.PerformanceId = p.Id) + 0.005;
