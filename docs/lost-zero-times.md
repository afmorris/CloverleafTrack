# Times that lost a zero

183 times on file look like the results page time with the zero dropped after the point: 17.08 was saved as 17.80. Found December 27, 2026 by comparing every result with its results page. **All were corrected on December 27, 2026** with `docs/imports/lost-zero-times-fix.sql`; "On file" is the old value. One differs from the page column: Nuckols, 2012 District 300M Hurdles, is now 46.29, her final (48.05 was the prelim).

Why this is an error and not hand timing:

- The same pages give ordinary hundredths (17.16, 16.41) for most other runners, so those meets were timed automatically.
- In 58 cases the next finisher ran faster than our time but not faster than the page time.
- From 2011 to 2015 not one time on file has a zero after the point. About 1 in 11 should.

The October comparison treated 27.06 as 27.6, so it counted these as matches. Meets without a results page can have the same error and are not listed.

| Date | Meet | Team | Event | Athlete | On file | Results page | Order proves it |
|---|---|---|---|---|---|---|---|
| 2003-05-29 | 2003 Division I Regional Track Meet | Girls | 800M | Hewit | 2:18.40 | 2:18.04 | yes |
| 2004-05-20 | 2004 Division I District Track Meet | Boys | 3200M | Hutson | 9:57.20 | 9:57.02 |  |
| 2004-05-27 | 2004 Division I Regional Track Meet | Boys | 300M Hurdles | Beebe | 39.20 | 39.02 |  |
| 2005-05-12 | 2005 Suburban League Championships | Boys | 110M Hurdles | Beebe | 15.20 | 15.02 |  |
| 2005-05-12 | 2005 Suburban League Championships | Boys | 200M | Hill | 25.80 | 25.08 | yes |
| 2005-05-12 | 2005 Suburban League Championships | Girls | 100M | Goodrow | 14.80 | 14.08 | yes |
| 2006-04-22 | 2006 Amherst Comet Relays | Boys | 4x800M Relay | Bates / Hill / Troike / Walkup | 8:25.30 | 8:25.03 |  |
| 2006-04-22 | 2006 Amherst Comet Relays | Girls | 100M | O'Rourke | 14.90 | 14.09 | yes |
| 2006-04-29 | 2006 Kimberly Relays | Boys | 110M Hurdles | Drake | 16.50 | 16.05 | yes |
| 2006-04-29 | 2006 Kimberly Relays | Boys | 800M | Walkup | 2:03.90 | 2:03.09 |  |
| 2006-04-29 | 2006 Kimberly Relays | Girls | 800M | Hewit | 2:27.60 | 2:27.06 |  |
| 2006-05-13 | 2006 Suburban League Championships | Boys | 200M | Neal | 24.40 | 24.04 | yes |
| 2006-05-13 | 2006 Suburban League Championships | Girls | 100M | Porter | 15.40 | 15.04 |  |
| 2006-05-13 | 2006 Suburban League Championships | Girls | 100M Hurdles | Rupp | 16.70 | 16.07 | yes |
| 2006-05-13 | 2006 Suburban League Championships | Girls | 4x400M Relay | Foster / Hewit / Rupp / Santelmann | 4:15.40 | 4:15.04 |  |
| 2007-03-30 | 2007 Wolverine Invitational | Boys | 200M | Roberts | 23.90 | 23.09 | yes |
| 2007-03-30 | 2007 Wolverine Invitational | Girls | 200M | Pekar | 28.20 | 28.02 |  |
| 2007-03-30 | 2007 Wolverine Invitational | Girls | 400M | Walkley | 1:07.50 | 1:07.05 |  |
| 2007-04-21 | 2007 Amherst Comet Relays | Boys | 100M | Roberts | 12.70 | 12.07 | yes |
| 2007-04-21 | 2007 Amherst Comet Relays | Boys | 1600M | Walkup | 5:04.40 | 5:04.04 |  |
| 2007-04-21 | 2007 Amherst Comet Relays | Boys | 3200M | Nehrenz | 11:18.90 | 11:18.09 |  |
| 2007-04-21 | 2007 Amherst Comet Relays | Boys | 4x1600M Relay | Luppino / Nehrenz / Troike / Walkup | 20:05.60 | 20:05.06 |  |
| 2007-04-21 | 2007 Amherst Comet Relays | Girls | 100M Hurdles | Rupp | 17.80 | 17.08 | yes |
| 2007-04-21 | 2007 Amherst Comet Relays | Girls | 800M Sprint Medley | Kilkenny / O'Rourke / Pekar / Santelmann | 1:57.40 | 1:57.04 |  |
| 2007-05-12 | 2007 Suburban League Championships | Boys | 4x400M Relay | Hill / Morrison / Riggs / Troike | 3:43.70 | 3:43.07 |  |
| 2008-04-19 | 2008 Husky Invitational | Boys | 4x400M Relay | Chidsey / Hill / Luppino / Riggs | 3:38.10 | 3:38.01 |  |
| 2008-04-19 | 2008 Husky Invitational | Girls | 100M Hurdles | Siegler | 19.20 | 19.02 |  |
| 2008-04-19 | 2008 Husky Invitational | Girls | 4x400M Relay | Geissman / Kilkenny / Luppino / Pekar | 4:21.70 | 4:21.07 |  |
| 2008-04-26 | 2008 Amherst Comet Relays | Girls | 100M | Arnold | 14.60 | 14.06 |  |
| 2008-04-26 | 2008 Amherst Comet Relays | Girls | 4x1600M Relay | Geissman / Luppino / Stahnke / Woodhall | 23:57.80 | 23:57.08 |  |
| 2008-05-17 | 2008 Suburban League Championships | Boys | 4x200M Relay | Ellis / Hemming / Livingood / Weir | 1:34.30 | 1:34.03 |  |
| 2008-05-17 | 2008 Suburban League Championships | Girls | 200M | Gokey | 29.70 | 29.07 | yes |
| 2008-05-17 | 2008 Suburban League Championships | Girls | 300M Hurdles | Foster | 49.30 | 49.03 | yes |
| 2008-05-17 | 2008 Suburban League Championships | Girls | 800M | Geissman | 2:32.50 | 2:32.05 |  |
| 2009-04-08 | 2009 Husky Invitational | Boys | 3200M | Nehrenz | 10:48.30 | 10:48.03 |  |
| 2009-04-08 | 2009 Husky Invitational | Girls | 3200M | Kalain | 14:03.60 | 14:03.06 |  |
| 2009-04-08 | 2009 Husky Invitational | Girls | 400M | Rybacki | 1:06.50 | 1:06.05 | yes |
| 2009-04-25 | 2009 Amherst Comet Relays | Boys | 3200M | Nehrenz | 10:36.10 | 10:36.01 |  |
| 2009-05-16 | 2009 Suburban League Championships | Boys | 110M Hurdles | Jarrett | 18.80 | 18.08 |  |
| 2009-05-16 | 2009 Suburban League Championships | Boys | 400M | Illig | 55.50 | 55.05 |  |
| 2009-05-16 | 2009 Suburban League Championships | Girls | 100M Hurdles | Rybacki | 16.70 | 16.07 | yes |
| 2009-05-16 | 2009 Suburban League Championships | Girls | 100M Hurdles | Siegler | 18.50 | 18.05 |  |
| 2010-03-27 | 2010 Elk Relays | Girls | 4x200M Relay | Dean / Detwiler / Elswick / Shaffer | 1:56.80 | 1:56.08 |  |
| 2010-04-27 | 2010 Amherst Comet Relays | Boys | 100M | Boltz | 12.70 | 12.07 | yes |
| 2010-04-27 | 2010 Amherst Comet Relays | Boys | 110M Hurdles | Sideris | 17.80 | 17.08 | yes |
| 2010-04-27 | 2010 Amherst Comet Relays | Boys | 300M Hurdles | Daubenmire | 43.90 | 43.09 | yes |
| 2010-05-15 | 2010 Suburban League Championships | Boys | 100M | Hemperly | 12.50 | 12.05 | yes |
| 2010-05-15 | 2010 Suburban League Championships | Boys | 300M Hurdles | Sideris | 50.90 | 50.09 |  |
| 2010-05-15 | 2010 Suburban League Championships | Boys | 400M | Laux | 1:01.20 | 1:01.02 |  |
| 2010-05-15 | 2010 Suburban League Championships | Boys | 4x800M Relay | Bruening / Connor / Luppino / Hissong | 8:52.40 | 8:52.04 |  |
| 2010-05-15 | 2010 Suburban League Championships | Girls | 200M | Elswick | 29.90 | 29.09 | yes |
| 2010-05-15 | 2010 Suburban League Championships | Girls | 200M | McDermott | 30.10 | 30.01 |  |
| 2010-05-15 | 2010 Suburban League Championships | Girls | 800M | McGraw | 2:39.40 | 2:39.04 |  |
| 2010-05-26 | 2010 Division I Regional Track Meet | Girls | 100M Hurdles | Rybacki | 16.90 | 16.09 | yes |
| 2011-03-26 | 2011 Elk Relays | Boys | 4x300M Shuttle Hurdles | Hearn / Laux / Miglich / Vondriska | 3:13.10 | 3:13.01 |  |
| 2011-03-26 | 2011 Elk Relays | Girls | 4x100M Shuttle Hurdles | Dean / Foster / Nuckols / Siegler | 1:11.10 | 1:11.01 |  |
| 2011-04-16 | 2011 Husky Invitational | Boys | 1600M | Hissong | 5:11.50 | 5:11.05 |  |
| 2011-04-16 | 2011 Husky Invitational | Girls | 400M | Eyring | 1:08.80 | 1:08.08 | yes |
| 2011-04-16 | 2011 Husky Invitational | Girls | 4x400M Relay | Elswick / Eyring / Nuckols / Shaffer | 4:23.30 | 4:23.03 |  |
| 2011-04-23 | 2011 Amherst Comet Relays | Girls | 100M | Detwiler | 13.90 | 13.09 | yes |
| 2011-04-23 | 2011 Amherst Comet Relays | Girls | 4x800M Relay | Casey / Donnelly / Hollopeter / Huff | 11:42.40 | 11:42.04 |  |
| 2011-05-14 | 2011 Suburban League Championships | Boys | 400M | Ellis | 55.80 | 55.08 |  |
| 2011-05-14 | 2011 Suburban League Championships | Girls | 100M | Dean | 14.30 | 14.03 | yes |
| 2011-05-18 | 2011 Division I District Track Meet | Boys | 400M | Weir | 53.40 | 53.04 |  |
| 2012-04-21 | 2012 Amherst Comet Relays | Boys | 100M | Miglich | 12.80 | 12.08 | yes |
| 2012-05-12 | 2012 Suburban League Championships | Boys | 110M Hurdles | Hearn | 18.30 | 18.03 |  |
| 2012-05-12 | 2012 Suburban League Championships | Boys | 1600M | Talabac | 4:50.80 | 4:50.08 |  |
| 2012-05-12 | 2012 Suburban League Championships | Boys | 200M | Beadnell | 29.50 | 29.05 |  |
| 2012-05-12 | 2012 Suburban League Championships | Boys | 300M Hurdles | Laux | 45.10 | 45.01 |  |
| 2012-05-12 | 2012 Suburban League Championships | Boys | 800M | Jarrett | 2:18.10 | 2:18.01 |  |
| 2012-05-12 | 2012 Suburban League Championships | Girls | 200M | Detwiler | 28.90 | 28.09 | yes |
| 2012-05-16 | 2012 Division I District Track Meet | Girls | 300M Hurdles | Nuckols | 48.50 | 48.05 |  |
| 2013-04-27 | 2013 Amherst Comet Relays | Boys | 3200M | Jarrett | 10:27.60 | 10:27.06 |  |
| 2013-05-11 | 2013 Bob Knoll Invitational | Boys | 1600M | Jarrett | 4:50.90 | 4:50.09 |  |
| 2013-05-11 | 2013 Bob Knoll Invitational | Girls | 4x200M Relay | Andrews / Honingman / Meckley / Rivera | 2:05.60 | 2:05.06 |  |
| 2013-05-18 | 2013 Suburban League Championships | Boys | 1600M | Egner | 5:31.70 | 5:31.07 |  |
| 2013-05-18 | 2013 Suburban League Championships | Boys | 800M | Laux | 2:06.80 | 2:06.08 |  |
| 2013-05-18 | 2013 Suburban League Championships | Girls | 300M Hurdles | Sommers | 56.80 | 56.08 |  |
| 2014-05-17 | 2014 Suburban League Championships | Girls | 300M Hurdles | Brandt | 51.50 | 51.05 | yes |
| 2014-05-17 | 2014 Suburban League Championships | Girls | 4x400M Relay | Swain / Gutschow / Hamilton / Freeland | 4:09.20 | 4:09.02 |  |
| 2014-05-21 | 2014 Division I District Track Meet | Boys | 4x100M Relay | Powell / Reinhart / Rivera / Witmer | 47.90 | 47.09 |  |
| 2014-05-21 | 2014 Division I District Track Meet | Girls | 1600M | Jeziorski | 6:02.20 | 6:02.02 |  |
| 2014-05-21 | 2014 Division I District Track Meet | Girls | 1600M | Rivera | 5:32.30 | 5:32.03 |  |
| 2014-05-21 | 2014 Division I District Track Meet | Girls | 3200M | Winnicki | 13:04.20 | 13:04.02 |  |
| 2015-04-16 | 2015 Ontario Relays | Boys | 3200M | Jarrett | 10:54.90 | 10:54.09 |  |
| 2015-04-16 | 2015 Ontario Relays | Girls | 4x100M Shuttle Hurdles | Andrews / Grabowski / Malena / Ross | 1:12.70 | 1:12.07 |  |
| 2015-04-25 | 2015 Triway Invitational | Boys | 110M Hurdles | Surrarrer | 19.80 | 19.08 | yes |
| 2015-04-25 | 2015 Triway Invitational | Boys | 800M | Haschak | 2:18.70 | 2:18.07 |  |
| 2015-04-25 | 2015 Triway Invitational | Boys | 800M | Martin | 2:17.70 | 2:17.07 |  |
| 2015-04-25 | 2015 Triway Invitational | Girls | 1600M | Rivera | 5:52.40 | 5:52.04 |  |
| 2015-04-25 | 2015 Triway Invitational | Girls | 200M | Swain | 29.70 | 29.07 | yes |
| 2015-04-25 | 2015 Triway Invitational | Girls | 3200M | Winnicki | 13:03.40 | 13:03.04 |  |
| 2015-04-25 | 2015 Triway Invitational | Girls | 4x200M Relay | Frank / Miller / Napholz / Swain | 1:55.30 | 1:55.03 |  |
| 2015-04-25 | 2015 Triway Invitational | Girls | 800M | Jeziorski | 2:33.30 | 2:33.03 |  |
| 2015-05-15 | 2015 Suburban League Championships | Boys | 200M | Powell | 24.70 | 24.07 |  |
| 2015-05-15 | 2015 Suburban League Championships | Girls | 4x400M Relay | Frank / Freeland / Hamilton / Swain | 4:07.60 | 4:07.06 |  |
| 2015-05-20 | 2015 Division I District Track Meet | Boys | 3200M | Egner | 10:44.60 | 10:44.06 |  |
| 2015-05-20 | 2015 Division I District Track Meet | Girls | 100M | Grabowski | 18.10 | 18.01 |  |
| 2015-05-20 | 2015 Division I District Track Meet | Girls | 400M | Swain | 1:00.50 | 1:00.05 | yes |
| 2015-05-20 | 2015 Division I District Track Meet | Girls | 4x800M Relay | Freeland / Hamilton / Rivera / Swain | 9:36.60 | 9:36.06 |  |
| 2016-04-16 | 2016 Mansfield Mehock Relays | Girls | 400M | Winnicki | 1:06.20 | 1:06.02 | yes |
| 2016-04-23 | 2016 Triway Invitational | Boys | 3200M | West | 11:30.40 | 11:30.04 |  |
| 2016-04-23 | 2016 Triway Invitational | Girls | 100M | Wilson | 14.20 | 14.02 |  |
| 2016-04-23 | 2016 Triway Invitational | Girls | 100M Hurdles | Richmond | 20.10 | 20.01 |  |
| 2016-04-23 | 2016 Triway Invitational | Girls | 300M Hurdles | Combs | 58.40 | 58.04 |  |
| 2016-04-29 | 2016 Orange Relays | Boys | 4x1600M Relay | Bailey / Nespeca / Ortega / Stepp | 21:10.70 | 21:10.07 |  |
| 2016-04-29 | 2016 Orange Relays | Girls | 4x1600M Relay | Freeland / Malena / Nagel / Rivera | 23:49.30 | 23:49.03 |  |
| 2016-05-11 | 2016 PTC Track Championships | Girls | 4x800M Relay | Rivera / Kurtz / Oliver / Freeland | 9:28.90 | 9:28.09 |  |
| 2016-05-11 | 2016 PTC Track Championships | Girls | 800M | Oliver | 2:23.90 | 2:23.09 |  |
| 2016-05-18 | 2016 Division II District Track Meet | Girls | 100M Hurdles | Richmond | 19.60 | 19.06 | yes |
| 2016-05-18 | 2016 Division II District Track Meet | Girls | 400M | Frank | 1:02.90 | 1:02.09 |  |
| 2017-02-04 | 2017 Oberlin College Grand Prix Series #3 | Boys | 200M | Wilker | 31.80 | 31.08 | yes |
| 2017-02-04 | 2017 Oberlin College Grand Prix Series #3 | Boys | 60M | Wilker | 9.60 | 9.06 |  |
| 2017-04-28 | 2017 Orange Relays | Boys | 4x200M Relay | McNeal / Stoehr / Stoner / Tober | 1:44.40 | 1:44.04 |  |
| 2017-04-28 | 2017 Orange Relays | Girls | 4x100M Relay | Boltz / Cornett / Keener / Wilson | 53.30 | 53.03 |  |
| 2017-05-10 | 2017 PTC Track Championships | Boys | 4x200M Relay | Oren / Scheck / Munchick / Curtis | 1:36.60 | 1:36.06 |  |
| 2018-02-03 | 2018 Oberlin College Grand Prix Series #3 | Boys | 800M | Szklarz | 2:39.40 | 2:39.04 | yes |
| 2018-02-03 | 2018 Oberlin College Grand Prix Series #3 | Girls | 200M | Keener | 29.20 | 29.02 | yes |
| 2018-04-27 | 2018 Orange Relays | Girls | 800M Sprint Medley | Boltz / Hansen / Keener / Kurtz | 1:58.50 | 1:58.05 | yes |
| 2018-05-09 | 2018 PTC Track Championships | Girls | 4x400M Relay | Freeland / Kurtz / Oliver / Wells | 4:34.40 | 4:34.04 |  |
| 2018-05-17 | 2018 Division II District Track Meet | Boys | 1600M | West | 5:13.20 | 5:13.02 |  |
| 2018-05-17 | 2018 Division II District Track Meet | Boys | 4x200M Relay | Holliday / Lormeau / Curtis / Haynes | 1:39.40 | 1:39.04 |  |
| 2018-05-17 | 2018 Division II District Track Meet | Boys | 4x800M Relay | Gucker / Holliday / Lormeau / Vaughan | 8:31.30 | 8:31.03 |  |
| 2018-05-17 | 2018 Division II District Track Meet | Girls | 100M | Keener | 13.90 | 13.09 | yes |
| 2018-05-17 | 2018 Division II District Track Meet | Girls | 3200M | Naples | 13:58.10 | 13:58.01 |  |
| 2018-05-17 | 2018 Division II District Track Meet | Girls | 4x800M Relay | Oliver / Kurtz / Freeland / Porras | 10:24.90 | 10:24.09 |  |
| 2019-02-02 | 2019 Oberlin College High School Meet #3 | Boys | 1600M | Gucker | 5:28.90 | 5:28.09 |  |
| 2019-02-02 | 2019 Oberlin College High School Meet #3 | Boys | 60M | Burkey | 8.10 | 8.01 | yes |
| 2019-02-02 | 2019 Oberlin College High School Meet #3 | Girls | 400M | Munchick | 1:08.90 | 1:08.09 | yes |
| 2019-04-27 | 2019 Nikki Reynolds Invitational | Boys | 110M Hurdles | Farnham | 20.40 | 20.04 |  |
| 2019-04-27 | 2019 Nikki Reynolds Invitational | Boys | 400M | Gynn | 59.70 | 59.07 |  |
| 2019-04-27 | 2019 Nikki Reynolds Invitational | Boys | 4x100M Relay | Gibson / Rivera / Swain / Yuravak | 49.50 | 49.05 |  |
| 2019-05-08 | 2019 PTC Track Championships | Boys | 200M | Wilson | 23.80 | 23.08 |  |
| 2019-05-08 | 2019 PTC Track Championships | Boys | 3200M | Chudzinski | 10:47.90 | 10:47.09 |  |
| 2019-05-08 | 2019 PTC Track Championships | Boys | 4x200M Relay | Ebaugh / Stepp / Wilson / Yuravak | 1:37.50 | 1:37.05 |  |
| 2021-01-30 | 2021 SPIRE Ohio Championship Preview Meet | Boys | 200M | Wilson | 24.80 | 24.08 | yes |
| 2021-02-20 | 2021 Youngstown State Open/High School Meet #4 | Boys | 200M | Wilson | 24.10 | 24.01 | yes |
| 2021-02-20 | 2021 Youngstown State Open/High School Meet #4 | Girls | 4x800M Relay | Jensch / Munchick / Porras / Yagersz | 11:24.10 | 11:24.01 |  |
| 2021-05-01 | 2021 Nikki Reynolds Invitational | Boys | 1600M | Stallings | 5:02.30 | 5:02.03 |  |
| 2021-05-01 | 2021 Nikki Reynolds Invitational | Girls | 100M Hurdles | Bailey | 18.60 | 18.06 | yes |
| 2021-05-10 | 2021 Smithie Frosh-Soph Invitational | Boys | 1600M | Naples | 5:11.90 | 5:11.09 |  |
| 2021-05-10 | 2021 Smithie Frosh-Soph Invitational | Boys | 3200M | Vaughn | 12:33.70 | 12:33.07 |  |
| 2022-02-19 | 2022 Akron Rubber City HS Open | Girls | 3200M | Stoner | 11:38.70 | 11:38.07 | yes |
| 2022-03-26 | 2022 Cloverleaf Early Bird Relays | Girls | 800M Sprint Medley | Cavey / Cavey / Gibson / Petrocci | 2:09.20 | 2:09.02 |  |
| 2022-04-22 | 2022 Green Twilight Relays | Boys | 800M Sprint Medley | Bittaker / Jerome / Kemp / Hamilton | 1:42.70 | 1:42.07 |  |
| 2022-04-22 | 2022 Green Twilight Relays | Girls | 4K Distance Medley | Barnett / Izzo / Monhemius / Yagersz | 14:52.30 | 14:52.03 |  |
| 2022-05-12 | 2022 Metro Athletic Conference Championships | Boys | 1600M | Malena | 4:33.40 | 4:33.04 |  |
| 2022-05-12 | 2022 Metro Athletic Conference Championships | Boys | 400M | Stallings | 54.40 | 54.04 |  |
| 2023-02-04 | 2023 Oberlin College High School Meet #3 | Boys | 200M | Young | 27.60 | 27.06 | yes |
| 2023-02-04 | 2023 Oberlin College High School Meet #3 | Boys | 60M Hurdles | Young | 10.30 | 10.03 | yes |
| 2023-02-04 | 2023 Oberlin College High School Meet #3 | Girls | 60M | Barnett | 9.80 | 9.08 | yes |
| 2023-04-04 | 2023 Ravenna-Streetsboro Double Dual | Boys | 200M | Medina | 25.20 | 25.02 | yes |
| 2023-04-04 | 2023 Ravenna-Streetsboro Double Dual | Boys | 400M | Miller | 58.20 | 58.02 |  |
| 2023-04-04 | 2023 Ravenna-Streetsboro Double Dual | Girls | 100M Hurdles | Strasser | 19.90 | 19.09 | yes |
| 2023-04-04 | 2023 Ravenna-Streetsboro Double Dual | Girls | 1600M | Stoner | 5:49.30 | 5:49.03 |  |
| 2023-04-04 | 2023 Ravenna-Streetsboro Double Dual | Girls | 200M | Bohan | 32.10 | 32.01 |  |
| 2023-04-04 | 2023 Ravenna-Streetsboro Double Dual | Girls | 200M | Gibson | 30.60 | 30.06 | yes |
| 2023-04-04 | 2023 Ravenna-Streetsboro Double Dual | Girls | 300M Hurdles | Goldsberry | 1:04.50 | 1:04.05 |  |
| 2023-04-04 | 2023 Ravenna-Streetsboro Double Dual | Girls | 4x100M Relay | Beers / Houk / Petrocci / Strasser | 58.50 | 58.05 |  |
| 2023-04-04 | 2023 Ravenna-Streetsboro Double Dual | Girls | 4x400M Relay | Barnett / Malikowski / Armogida / Cavey | 4:25.30 | 4:25.03 |  |
| 2023-04-08 | 2023 Tom Fasko Medina Relays | Boys | 200M | Himes | 25.20 | 25.02 | yes |
| 2023-04-08 | 2023 Tom Fasko Medina Relays | Girls | 4x1600M Relay | Hibler / Snyder / Stoner / Yagersz | 22:59.30 | 22:59.03 |  |
| 2023-05-08 | 2023 Stars of Track and Field | Boys | 110M Hurdles | Hankins | 19.30 | 19.03 | yes |
| 2023-05-08 | 2023 Stars of Track and Field | Boys | 1600M | Bowman | 5:14.50 | 5:14.05 |  |
| 2023-05-08 | 2023 Stars of Track and Field | Boys | 200M | Randall | 27.70 | 27.07 | yes |
| 2023-05-08 | 2023 Stars of Track and Field | Boys | 400M | Brode | 1:02.10 | 1:02.01 |  |
| 2023-05-08 | 2023 Stars of Track and Field | Boys | 800M | Mencke | 2:22.90 | 2:22.09 | yes |
| 2023-05-08 | 2023 Stars of Track and Field | Girls | 1600M | Gucker | 5:50.70 | 5:50.07 |  |
| 2023-05-08 | 2023 Stars of Track and Field | Girls | 1600M | Izzo | 6:11.30 | 6:11.03 | yes |
| 2023-05-08 | 2023 Stars of Track and Field | Girls | 200M | Evans | 33.60 | 33.06 | yes |
| 2023-05-08 | 2023 Stars of Track and Field | Girls | 400M | Jensch | 1:06.80 | 1:06.08 | yes |
| 2023-05-11 | 2023 Metro Athletic Conference Championships | Boys | 3200M | Neville | 10:46.90 | 10:46.09 |  |
| 2023-05-11 | 2023 Metro Athletic Conference Championships | Boys | 400M | Jerome | 54.70 | 54.07 | yes |
| 2023-05-11 | 2023 Metro Athletic Conference Championships | Boys | 4x800M Relay | Stallings / Herdman / Myers / Gucker | 8:08.70 | 8:08.07 |  |
| 2023-05-11 | 2023 Metro Athletic Conference Championships | Boys | 800M | Herdman | 1:56.80 | 1:56.08 |  |
| 2023-05-11 | 2023 Metro Athletic Conference Championships | Girls | 100M | Kelly | 13.80 | 13.08 | yes |
| 2023-05-11 | 2023 Metro Athletic Conference Championships | Girls | 200M | Evans | 26.70 | 26.07 |  |
| 2023-05-19 | 2023 Division I District Track Meet | Boys | 800M | Herdman | 1:55.80 | 1:55.08 | yes |
| 2023-05-19 | 2023 Division I District Track Meet | Boys | 800M | Stallings | 2:02.80 | 2:02.08 |  |
| 2023-05-19 | 2023 Division I District Track Meet | Girls | 100M | Kelly | 13.10 | 13.01 |  |
| 2023-05-19 | 2023 Division I District Track Meet | Girls | 200M | Evans | 26.50 | 26.05 |  |
| 2023-05-19 | 2023 Division I District Track Meet | Girls | 3200M | Snyder | 12:16.70 | 12:16.07 |  |
| 2023-05-19 | 2023 Division I District Track Meet | Girls | 3200M | Stoner | 11:37.70 | 11:37.07 |  |

## Three more, found by the data quality report

Corrected on December 27, 2026 by `docs/imports/2015-tallmadge-dual-and-fixes.sql`. They were missed above because these results pages had not been saved, or spell the name differently (Bresnahan).

| Date | Meet | Team | Event | Athlete | Was | Now |
|---|---|---|---|---|---|---|
| 2022-05-06 | 2022 Fairless Twilight Invitational | Boys | 100M | Yuravak | 12.90 | 12.09 |
| 2023-04-04 | 2023 Ravenna-Streetsboro Double Dual | Boys | 200M | Bresnehan | 27.80 | 27.08 |
| 2023-04-29 | 2023 Nikki Reynolds Invitational | Boys | 200M | Kurtz | 25.60 | 25.06 |
