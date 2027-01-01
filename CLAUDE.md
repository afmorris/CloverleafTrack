# CloverleafTrack — Codebase Guide

CloverleafTrack is an ASP.NET Core MVC web application (.NET 8+) that tracks high school track & field results — athletes, meets, performances, and all-time leaderboards.

---

## AI Documentation Convention

| Where | Purpose |
|---|---|
| `CLAUDE.md` *(this file)* | What the code *is* right now: architecture, conventions, invariants, and the **Active Gotchas** at the end. Must be enough on its own to work safely, because Hindsight is not reachable from CI, other tools or away from Tony's network. |
| **Hindsight** (tag `project:cloverleaftrack`) | How it got here: decisions, reasons, lessons, and what was deployed when. All new history goes here. |
| Pull request description | The full write-up of a change (what, why, key files, watch out). Hindsight stores short facts and drops detail from long text, so the detail lives here. |
| `BRAIN.md` | Frozen archive of entries [C1]-[C144] (up to 2026-12-10). Never add to it. |

**When starting a session:** read `CLAUDE.md`, then recall from Hindsight for the area you are about to touch. For anything older, or when a comment cites a `[C#]`, run `grep -n "keyword" BRAIN.md` and read only the matching entries (it is ~3,000 lines). When sources conflict, the current code wins, then the newest dated note.

**When completing a change** that is not self-evident from the code (a non-obvious root cause, behavior that deviates from what you'd expect, an architectural decision, a pattern that avoids a class of bugs):

1. Write it up in the pull request description: what changed, why, key files, watch out.
2. Save it to Hindsight as several short single-fact memories tagged `project:cloverleaftrack`, each naming the PR or issue. If it replaces an older fact, say so.
3. Update `CLAUDE.md` if the current state changed. If the watch-out is a trap that will keep applying, add a one-line **Active Gotcha** too: a trap must never live only in Hindsight. Remove gotchas when they stop being true.

New comments and gotchas cite the issue or PR number (`issue #46`); existing `[C#]` citations stay valid and point to `BRAIN.md`. If Hindsight can't be reached, say so and still do steps 1 and 3. Exact old data values that a script overwrites belong in that script's comments, not in Hindsight.

---

## Solution Structure

```
CloverleafTrack.sln
├── CloverleafTrack.Web/          # ASP.NET Core MVC host — controllers, views, wwwroot
├── CloverleafTrack.Services/     # Business logic layer
├── CloverleafTrack.DataAccess/   # Dapper repositories + DTOs + interfaces
├── CloverleafTrack.Models/       # Domain model classes + all enums
├── CloverleafTrack.ViewModels/   # ViewModels scoped to each feature area
├── CloverleafTrack.Infrastructure/  # (placeholder, currently empty)
├── CloverleafTrack.Tests/        # xUnit unit tests (Unit/Services/ and Unit/Utilities/)
└── coach/                        # Cloverleaf Coach: separate Cloudflare Worker + D1 site (TypeScript), see below
```

Frontend: **Tailwind CSS v4** (config at `tailwind.config.js` / `postcss.config.js`, npm/pnpm managed).

---

## Cloverleaf Coach (coach/)

The interactive coaching tools at **coach.cloverleaftrack.com** are a separate app: a Cloudflare Worker (Hono,
TypeScript) serving static pages from `coach/public` and a JSON API under `/api/*`, with a D1 (SQLite) database.
It shares no code with the .NET solution. Sign-in is Cloudflare Access in front of the hostname; the Worker only
reads `Cf-Access-Authenticated-User-Email`. Deployed by `.github/workflows/coach-deploy.yml`. Setup and local dev:
`coach/README.md`. Design: BRAIN.md [C133].

- **Data flows one way, home → Cloudflare.** `GET /Admin/CoachSnapshot` (`CoachSnapshotController` →
  `ICoachSnapshotRepository`) returns active athletes, individual events, seasons, each athlete's best mark per event
  per season (marks only), and the last two seasons' meets. `coach/scripts/push-snapshot.sh` POSTs it nightly to
  `/api/snapshot` (bearer token `SNAPSHOT_TOKEN`), which replaces the D1 snapshot tables in one batch.
- **Snapshot tables are read-only copies**; coach-owned tables (`workouts`, later plans) refer to snapshot ids with
  no foreign keys, because the snapshot is emptied and refilled each load.
- **Goal-pace builder** (`/pace`, `?workout=N` opens a saved one): pick an athlete's running event (PR / latest
  season best) or type a goal, add sets (reps × distance @ effort %, rest), get even-pace rep targets and splits,
  save/print. Math in `coach/public/js/pace.js`. Effort % is a share of goal *speed*: target = goal × (rep / race) ÷
  (effort / 100).
- **Practice plans** (`/practice?week=` week grid, `/practice/edit?id= | ?date=&template=` editor): a plan has a date,
  title, event groups (sprints, hurdles, distance, jumps, throws), notes, and an ordered list of **blocks** (kind,
  title, minutes, groups, details; a `workout` block may link a goal-pace workout; a `measured` block has attempts and
  recorded marks per athlete). Several plans per day are allowed. Copy to another date drops recorded marks. The week
  grid also shows that week's meets and season phase. Practice length = the longest group's time, not the sum,
  because groups train side by side (`practiceLength`).
- **Template library** (`/templates`, `/templates/edit`): same block model. 12 built-in templates are seeded by
  `migrations/0002_plans.sql` and are read-only (copy to edit). `migrations/0003_throws_templates.sql` adds 16
  editable throws templates for 2026-27 (BRAIN.md [C136]), named by the throws program's phase labels (M0-M4,
  "(any phase)") so they sort in season order. `0004_winter_lifting.sql` adds five "Throws (winter): ..." off-season
  lifting templates with their own block cycle ([C137]); `0005_team_winter_lifting.sql` replaces their Lift 1/2/3
  and Strength check with four team "Winter lifting: Lift A/B (Dec | Jan-Feb)" templates ([C140]). Adding a template to a plan merges its groups in and
  shares an existing warm-up / cool-down instead of repeating it (`mergeTemplateBlocks`).
- **Season plan** (`/season`, `?id=`): named date range with an optional first practice and phases (off-season,
  general prep, specific prep, competition, championship, transition; volume and intensity 1-5, focus). Before the
  first practice is off-season ("Winter lifting"), its own phase and week count ("Off 1", ...); season weeks count
  from 1 at the first practice (`labelWeeks`, BRAIN.md [C137]). Timeline bar with meet ticks, week-by-week table with
  meets and practice counts per week. "Suggest from meets" builds phases from the snapshot meet schedule
  (`suggestPhases`). Phases may not overlap or leave the plan's dates (`phaseProblems`, enforced by the API).
- **Practice summary** (`/practice/summary?plan=N`): a season plan's practices week by week, one row per practice
  (time read from the start of the notes by `planTime`, length, blocks), with phases and meets; printable (BRAIN.md [C138]).
- **Athlete week** (`/practice/athletes?week=`): one week rewritten for athletes (time, place, weekly focus, blocks,
  meet logistics; no coach notes or marks), copied into an Apptegy message or printed to PDF. Athletes never sign in
  to Coach; Apptegy is how they see plans (BRAIN.md [C139]).
- **Winter lifting** (`/lifting`): the whole team's Starting Strength-style winter program, workouts, warm-up set
  rules with a calculator, and a printable rack chart; `/lifting/card` prints one work-weight card per athlete, two per
  letter page ([C142]). `coach/public/js/lifting.js` is the single source; the
  templates migration and the one-time dated-plan load are generated from it by `coach/scripts/winter-lifting-sql.mjs`
  (BRAIN.md [C140]).
- Blocks and groups are stored as JSON columns (`blocks_json`, `groups_json`); the API validates every write in
  `src/validate.ts`. Logic shared by the browser, the Worker, and vitest lives in plain ES modules in
  `coach/public/js/` (`pace.js`, `dates.js`, `practice.js`, `season.js`, `lifting.js`); page scripts are `*-page.js` /
  `practice-week.js` / `editor-page.js` (one editor for plans and templates, by `body[data-mode]`).

---

## Request Lifecycle

```
HTTP Request
  → Controller (CloverleafTrack.Web)
    → Service (CloverleafTrack.Services)
      → Repository (CloverleafTrack.DataAccess)
        → SQL Server (Dapper, raw SQL / stored procs)
      ← DTO or Model
    ← ViewModel built from model/DTO
  ← Razor View rendered with ViewModel
```

- Controllers are thin: call service, pass ViewModel to view.
- Services own business logic and ViewModel mapping.
- Repositories own all SQL. They return domain `Models` or `Dtos`.
- Views never call services or repositories directly.

---

## Key Enums (CloverleafTrack.Models/Enums/)

```csharp
enum EventType : short
{
    Field = 0,        // individual field (jumps, throws, pole vault)
    Running = 1,      // individual running
    FieldRelay = 2,   // relay of a field event (e.g. distance medley throws)
    RunningRelay = 3, // 4x100, 4x400, etc.
    JumpRelay = 4,    // relay of a jump event
    ThrowsRelay = 5   // relay of a throws event
}

enum Environment : short  // NOTE: aliases clash — always use full name or alias
{
    Outdoor = 1,
    Indoor = 2
}

enum EventCategory : short
{
    Sprints = 0, Distance = 1, Throws = 2, Jumps = 3, Relays = 4, Hurdles = 5
}

enum Gender : short  { Male = 1, Female = 2, Mixed = 3 }

enum MeetEntryStatus  // digitizing pipeline status
{
    NotAvailable = 0, Scanned = 1, Placeholder = 2, Entered = 3
}

enum SeasonStatus
{
    Draft = 1, Importing = 2, Partial = 3, RecordOnly = 4, Complete = 5
}

enum ResultStatus : byte  // Performances.ResultStatus
{
    Mark = 0, NoMark = 1 /*NM*/, NoHeight = 2 /*NH*/, DidNotFinish = 3 /*DNF*/, Disqualified = 4 /*DQ*/,
    NotOnFile = 5 /*the place is known, the mark is not*/
}

enum MeetLevel : short { Varsity = 1, JV = 2 }  // JV = e.g. Frosh-Soph invitationals

enum MeetType : short
{
    Dual = 1,       // two teams (us vs. one opponent)
    DoubleDual = 2, // three teams (us vs. two opponents, scored independently per pair)
    Invitational = 3 // multi-team; configurable scoring template
}
```

`Environment` conflicts with `System.Environment`. All files that use it add:
```csharp
using Environment = CloverleafTrack.Models.Enums.Environment;
```

---

## Core Domain Models (CloverleafTrack.Models/)

| Model | Key fields |
|---|---|
| `Season` | Id, Name, StartDate, EndDate, IsCurrentSeason, Status, ScoringEnabled, Meets |
| `Meet` | Id, Name, Date, Environment, HandTimed, LocationId, SeasonId, EntryStatus, MeetType, MeetLevel (Varsity/JV — JV meets are excluded from percentile-based MeetScore components), ScoringTemplateId?, OfficialResultsUrl? (the meet on athletic.net or similar, http/https only; worded "Meet page" until the meet day, "Official results" after; shown on the meet page), Participants, Slug (computed via Slugify), ResultsUrl |
| `ScoringTemplate` | Id, Name, IsBuiltIn, Places |
| `ScoringTemplatePlace` | Id, ScoringTemplateId, Place, Points |
| `MeetParticipant` | Id, MeetId, SchoolName, SortOrder |
| `MeetEventScoringOverride` | Id, MeetId, EventId, ScoringTemplateId |
| `MeetScoreMark` / `MeetScoreResult` | Not tables. Flattened per-performance input to, and result of, `MeetScoreCalculator` (see MeetScore section) |
| `MeetEntry` | Id, MeetId, EventId, AthleteId? (null for relay), PerformanceId? (null until result entered), Athletes (relay junction) |
| `MeetEntryAthlete` | Id, MeetEntryId, AthleteId |
| `MeetPlacing` | Id, MeetId, PerformanceId, MeetParticipantId? (null for invitational), Place, FullPoints, SplitPoints |
| `Location` | Id, Name, City, State, ZipCode, Country |
| `Event` | Id, Name, EventKey, EventType, EventCategory, Gender, Environment, AthleteCount, SortOrder, EventCategorySortOrder, IsLegacy (a race in yards; computed by the database from the name) |
| `Athlete` | Id, FirstName, LastName, Gender, GraduationYear, GraduationYearIsEstimate (the last season they appear in, because no source gives the year), IsActive |
| `Performance` | Id, AthleteId (null for relay), EventId, MeetId, PRAtTime / PreviousBest / SRAtTime (PR / school record **at the time it was set**, permanent — see below), TimeSeconds, DistanceInches, ResultStatus (Mark/NM/NH/DNF/DQ — non-Mark rows have **no** mark, see below), SortedAthleteHash, SchoolRecord, SeasonBest, PersonalBest, AllTimeRank (nullable int, not a DB column — populated by queries that join Leaderboards), Percentile (nullable byte, not a DB column — populated by queries that join PerformancePercentiles) |
| `PerformanceAthlete` | Id, PerformanceId, AthleteId — relay junction table |
| `PerformanceRound` | Id, PerformanceId, Round (1 Prelim / 2 Semi / 3 Final), TimeSeconds — optional display-only child rows for running/relay performances that ran rounds; `Performance.TimeSeconds` is the best (min). Chain shows only with ≥2 rounds. Field-event rounds are just attempts in `PerformanceAttempts`. See BRAIN.md [C55] |
| `PerformanceBar` | Id, PerformanceId, HeightInches, Outcome (`O`/`XO`/`XXO`/`XXX`/`P`/`XP`/`XXP`; X miss, O clear, P pass) — optional display-only bar ladder for individual high jump / pole vault; `Performance.DistanceInches` is the best cleared bar. Shown as height chips on the meet and athlete pages. See BRAIN.md [C60] |

**Relay performances** set `AthleteId = null` on `Performance` and link athletes via `PerformanceAthletes` table. `SortedAthleteHash` is a nullable string on `Performance` (no NOT NULL constraint enforced at app layer).

**Important caveat about performance flags:** The `PersonalBest` and `SchoolRecord` flags on relay `Performance` rows are **not reliably set** by the admin entry flow. Additionally, `SchoolRecord` on **any** Performance row (individual or relay) is a snapshot — it is **not cleared** when a newer performance supersedes the record. `sp_RebuildLeaderboards` keeps the `Leaderboards` table current but does NOT retroactively clear old `SchoolRecord` flags. Do not depend on `p.SchoolRecord` to mean "is currently the school record." Instead:
- Relay "PR" per event = best time (MIN TimeSeconds) or best distance (MAX DistanceInches) across all performances for that event
- School record (individual or relay) = AllTimeRank == 1 on the Leaderboards table

**No-mark results (NM / NH / DNF / DQ):** `Performance.ResultStatus != Mark` means the athlete competed but has no time or distance — both `TimeSeconds` and `DistanceInches` are NULL (`CK_Performances_MarkOrStatus`). They are display-only: `sp_RebuildLeaderboards` already filters every rank/PB/SB/percentile/statistics step on `<mark> IS NOT NULL`, so they never rank or count toward percentiles; they earn no `MeetPlacing`/points; they appear on the meet page and the athlete's season lists as a muted `NM`/`NH`/`DNF`/`DQ` pill (`.chip-nomark`) with any attempt series/bars; and they count toward the 4-events-per-meet check. `AthleteRepository.GetAllPerformancesForAthleteAsync` deliberately returns marks only — no-mark rows come from `GetNoMarkResultsForAthleteAsync` and are merged in by `AthleteService` for the season lists alone. See BRAIN.md [C67].

**PR / SR at the time (BRAIN.md [C118]):** `PersonalBest` and `SchoolRecord` mean "current best" and are cleared by later improvements, so they cannot credit growth. `PRAtTime` (beat all earlier marks by that athlete in that event, or their first mark; `PreviousBest` holds the earlier best, NULL on a debut) and `SRAtTime` (beat all earlier marks in the event; the event's first mark counts — it was the record). "Earlier" orders by meet day, meet time, then round (prelim < semi < final), then best-first are permanent and rebuilt by `sp_RebuildRecordHistory` (called from `sp_RebuildLeaderboards`). Meet-page chips, athlete season lists/counts, meet/season/home PR and SR counts use them; the Personal Records table and the row tint / `IsSchoolRecord` still mean the current best / current record. `IsPersonalBest` on the meet and athlete performance view models means PR-at-the-time.

**Counting school records set (December 2026 audit):** a season's or athlete's "school records set" counts an event when a mark beat an earlier one (`BrokeRecord`: `SRAtTime` and an earlier-dated mark in the event) or is still the record. A first mark on file that has since been beaten is not counted. The season wrap, `/seasons`, `/meets`, the home page, the athlete wrap and both fact sheets follow this. One meet's chips and count still use `SRAtTime`.

**A tied best belongs to the first meet it was done at**, all-time badge included: `sp_RebuildLeaderboards` breaks ties by meet date (`docs/migration_leaderboard_ties.sql`) and `AthleteService.FirstOfEqual` picks the same row.

**Field vs. running determination:**
```csharp
// Field events (higher distance is better):
EventType.Field, FieldRelay, JumpRelay, ThrowsRelay  → DistanceInches
// Running events (lower time is better):
EventType.Running, RunningRelay                       → TimeSeconds
```

Slug generation uses the `Slugify` NuGet package (`SlugHelper`). `Meet.Slug` is a computed property, not stored in DB.

---

## Web Project Layout (CloverleafTrack.Web/)

### Public controllers (Controllers/)
| Controller | Route | Purpose |
|---|---|---|
| `HomeController` | `/` | Homepage stats, highlights, upcoming meets |
| `SeasonsController` | `/seasons` | Season list, season wrap (`/seasons/{name}/wrap`, also served at `/seasons/{name}`), one-page poster (`/seasons/{name}/wrap.pdf`) and season scoring (`/seasons/{name}/scoring`). See "Seasons and the Season Wrap" |
| `MeetsController` | `/meets` | Meet list + meet detail page |
| `RosterController` | `/roster`, `/roster/former` | This year's team by event group; former athletes by class |
| `AthletesController` | `/athletes/{slug}` | Athlete career detail — NOTE: route is `/roster/{slug}` via `RosterController`, not `AthletesController`. `RosterController` also serves the athlete career wrap (`/roster/{slug}/wrap` page + `/roster/{slug}/wrap.pdf` poster, linked from the athlete page so the static export includes them — BRAIN.md [C126]) |
| `LeaderboardController` | `/events` (legacy `/leaderboard` 301-redirects here — see BRAIN.md "Events IA") | School records, and one page per event |

### Admin area (Areas/Admin/)
| Controller | Route | Purpose |
|---|---|---|
| `DashboardController` | `/Admin/Dashboard` | Stats overview, data quality issues |
| `DataQualityController` | `/Admin/DataQuality` | Read-only list of data that is probably wrong, with links to fix it; `List` returns it as JSON. See "Data Quality Report" |
| `AthletesController` | `/Admin/Athletes` | CRUD athletes |
| `MeetsController` | `/Admin/Meets` | CRUD meets (now includes MeetType, participants) |
| `PerformancesController` | `/Admin/Performances` | Performance entry form + CRUD |
| `EventsController` | `/Admin/Events` | CRUD events |
| `LocationsController` | `/Admin/Locations` | CRUD locations |
| `SeasonsController` | `/Admin/Seasons` | CRUD seasons (now includes ScoringEnabled) |
| `ScoringTemplatesController` | `/Admin/ScoringTemplates` | CRUD scoring templates + places; built-in templates cannot be deleted |
| `MeetEntriesController` | `/Admin/MeetEntries` | Pre-meet entry tracking + post-meet result/placing entry |
| `MeetImportController` | `/Admin/MeetImport?meetId=N` | Review-then-apply import of a meet's results and pre-meet entries from a JSON file prepared in chat (`docs/meet-results-format.md`, skill `prepare-meet-results`); `Context` endpoint lists exact event names/athletes. The site itself has no AI. Planner is pure (`Web/Import/MeetImportPlanner.cs`); apply is one transaction + one leaderboard rebuild. See BRAIN.md [C122] |
| `MeetSummariesController` | `/Admin/MeetSummaries` | Review/approve/edit/delete AI meet recaps (`MeetSummaries` table) + `List`/`FactSheet`/`Import` endpoints used by the generate-*-summaries skills. **Not shown on the public site** (see the AI summaries gotcha) — see BRAIN.md [C50], [C51] |
| `SeasonSummariesController` | `/Admin/SeasonSummaries` | Review/approve/edit/delete the optional written "season in words" (`SeasonSummaries` table, one per season) + `List`/`FactSheet`/`Import` for the `generate-season-summary` skill (`Import` refuses to replace an Approved summary without `overwrite=true`). Approved text shows on `/seasons/{name}/wrap` — see BRAIN.md [C124] |
| `AthleteSummariesController` | `/Admin/AthleteSummaries` | Review/approve/edit/delete AI athlete career recaps by graduation class (`AthleteSummaries` table; default = last graduated class; lists only athletes who competed in their senior school year) + `List`/`FactSheet`/`Import` for the `generate-athlete-summary` skill. **Not shown on the public site** — see BRAIN.md [C52], [C54] |

Admin area has **no authentication** — it is expected to be protected at the infrastructure layer.

### Utilities (Web/Utilities/)
- `PerformanceFormatHelper` — static helpers for parsing/formatting time (`ParseTime`, `FormatTime`) and distance (`ParseDistance`, `FormatDistance`). Both `PerformancesController` and `SeasonService` duplicate some of this logic; `Edit` action uses the helper, `Create` action uses inline private methods.
- `SessionExtensions` — helpers for storing int/string in session.

---

## Data Access (CloverleafTrack.DataAccess/)

**ORM:** Dapper with raw SQL. No EF Core.

**Connection:** `SqlConnectionFactory` wraps `Microsoft.Data.SqlClient`. Registered as `IDbConnectionFactory` in DI. Connection string key: `DefaultConnection`.

### Repository split: public vs. admin

Each entity has **two** repository interfaces/implementations:
- `I{Entity}Repository` / `{Entity}Repository` — read-only queries for public views
- `IAdmin{Entity}Repository` / `Admin{Entity}Repository` — full CRUD for admin area

### Key SQL patterns
- Multi-table queries use Dapper multi-mapping (`splitOn: "Id,Id,Id"`).
- Relay athlete names for display: `STRING_AGG(a.FirstName + ' ' + a.LastName, '|~|')` — separator is `|~|`, format is `FirstName LastName`. Split on `|~|` in C# to get individual names.
- After any Performance insert/update/delete: `EXEC sp_RebuildLeaderboards` is called to recalculate the `Leaderboards` table.
- `GetMeetsForSeasonAsync` returns meets `ORDER BY m.Date ASC` (ascending) from SQL.
- `AthleteRepository.GetAllPerformancesForAthleteAsync` uses a **UNION ALL** to combine individual performances (`WHERE p.AthleteId = @AthleteId`) with relay performances (`INNER JOIN PerformanceAthletes pa ON pa.PerformanceId = p.Id WHERE pa.AthleteId = @AthleteId AND p.AthleteId IS NULL`). The relay branch includes `STRING_AGG` of team members as `RelayAthletes`.

### DTOs (DataAccess/Dtos/)
Dtos are used for complex query results that span multiple tables and don't map directly to a model. Examples: `MeetPerformanceDto`, `TopPerformanceDto`, `LeaderboardDto`, `RecordBreakDto`, `AthletePerformanceDto`.

`AthletePerformanceDto` includes:
- `RelayAthletes` (nullable string, `|~|`-separated) — null for individual performances, populated for relay performances
- `SeasonStartDate` — used for correct descending season ordering in the service layer

---

## Services (CloverleafTrack.Services/)

| Service | Key methods |
|---|---|
| `SeasonService` | `GetSeasonCardsAsync`, `GetSeasonDetailsAsync` |
| `MeetService` | `GetMeetsIndexAsync`, `GetMeetDetailsAsync` |
| `AthleteService` | `GetAthleteDetailsAsync` — athlete career/roster detail page |
| `LeaderboardService` | `GetRecordsPageAsync`, `GetEventPageAsync`, `GetLeaderboardAsync` (search index) |
| `HomeService` | Home page data; `HomePageBuilder` (pure, tested) decides what the page is about and words it |

`MeetService.GetMeetsIndexAsync` groups all meets by season (seasons ordered descending by start date), then orders meets within each season **ascending by date**; `MeetsPageBuilder` turns that into months, newest first.

`MeetService.BuildOrderedEventGroups` orders meet results: Sprints → Distance → Hurdles → Running Relays → Jumps → Jump Relays → Throws → Throw Relays. Mixed-gender relay performances (`EventGender == Gender.Mixed`) are split into `MixedEvents` on `MeetDetailsViewModel`.

`SeasonService.GetSeasonNamesWithResultsAsync` lists the seasons that have at least one mark (search uses it).

`LeaderboardService.GetLeaderboardAsync` splits performances into Boys/Girls/Mixed × Outdoor/Indoor, producing six lists on `LeaderboardViewModel`. Only the search index uses it; the page uses `GetRecordsPageAsync`.

`LeaderboardService.GetEventPageAsync(eventKey)` loads every mark for one event and hands it to `EventPageBuilder` (see "Event Page").

`AthleteService.GetAthleteDetailsAsync`:
- **Personal Records table**: individual PRs use `PersonalBest = true` flag; relay PRs use best-per-event (min time / max distance) regardless of flag
- **Hero TotalPRs**: individual performances only (`PersonalBest = true && RelayAthletes == null`)
- **Hero TotalSchoolRecords**: all performances (individual and relay) where `AllTimeRank == 1`, distinct by EventId. Does NOT use the `SchoolRecord` DB flag — it is a stale snapshot.
- **Season grouping**: ordered by `SeasonStartDate DESC` using the DTO field, not season name string
- **`IsSchoolRecord` everywhere** (PersonalRecordViewModel, IndividualPerformanceViewModel, SeasonPerformanceViewModel.SchoolRecordCount): all use `AllTimeRank == 1` — never the `SchoolRecord` flag

`AthleteService.GetActiveAthletesGroupedByEventCategoryAsync`:
- Relay events are mapped to individual sport categories via `GetRosterCategory(Event)` so relay-only athletes appear in the correct section (Sprints, Distance, Jumps, or Throws) rather than being invisible
- `RunningRelay` → `Sprints` unless the event name contains distance keywords ("distance medley", "dmr", "800", "1500", "1600", "mile", "2000", "3200") → `Distance`
- `JumpRelay` → `Jumps`; `ThrowsRelay`/`FieldRelay` → `Throws`

---

## Mixed Relay Support

Mixed relays (both boys and girls athletes on the same team) use `Gender.Mixed` (= 3) on the `Event` row.

**Display surfaces:**
- **Meet page**: a mixed relay is in both the girls and the boys results, and counted once
- **Records page**: a mixed relay is in both the boys and the girls relay list, and counted once
- **Roster Details**: mixed relay appearances show in the athlete's season performance section and personal records table like any other relay

**Admin entry**: `AdminAthleteRepository.GetAthletesForMeetAsync` skips the gender filter when `gender == Gender.Mixed`, so both boys and girls appear in the athlete dropdown for mixed relay events.

**Database**: Mixed relay event rows go in the `RunningRelayEvents` table (UNIQUEIDENTIFIER Id, no EventKey column). The `Events` table (used by app repositories) must also have corresponding rows for mixed relay events to appear in performance entry and leaderboards.

---

## ViewModels (CloverleafTrack.ViewModels/)

Organized by feature area, mirroring the controller structure. Admin ViewModels live in `Admin/` subdirectories.

### Admin Performance entry ViewModel (key fields)
```csharp
class PerformanceEntryViewModel {
    int MeetId, EventId;
    int? AthleteId;              // null for relay
    string? TimeInput;           // user-entered time string
    string? DistanceInput;       // user-entered distance string
    List<int> RelayAthleteIds;   // bound from RelayAthleteIds[0..3]
    EventType EventType;
    int EventAthleteCount;       // drives relay vs. individual UI
    // + dropdown option lists: Meets, Events, Athletes
}
```

### Athlete detail ViewModels (key fields)
```csharp
class AthleteTopEventViewModel {
    string EventName, Performance;
    int? AllTimeRank;
    Environment Environment;    // used to show ☀️ Outdoor / 🏢 Indoor badge in hero
}

class PersonalRecordViewModel {
    // ...standard fields...
    bool IsSchoolRecord;        // set by service: AllTimeRank == 1 for both individual and relay
    string? RelayAthletes;      // null for individual; |~|-separated names for relay
    bool IsRelay;               // => RelayAthletes != null
    string[] RelayMembers;      // => RelayAthletes.Split("|~|")
}

class IndividualPerformanceViewModel {
    // ...standard fields...
    string? RelayAthletes;      // null for individual; |~|-separated names for relay
    bool IsRelay;               // => RelayAthletes != null
    string[] RelayMembers;      // => RelayAthletes.Split("|~|")
}
```

### Leaderboard ViewModels
`LeaderboardViewModel` has six category lists:
- `BoysOutdoor`, `BoysIndoor`
- `GirlsOutdoor`, `GirlsIndoor`
- `MixedOutdoor`, `MixedIndoor`

`RecordsPageViewModel` is the Records page.

`EventPageViewModel` is the event page, for individual events and both kinds of relay.

---

## Performance Entry Form — Important Behavior

The admin performance entry form (`Areas/Admin/Views/Performances/Create.cshtml`) uses **jQuery AJAX** for dynamic UX:

1. **Meet selection** → AJAX `GET /Admin/Performances/GetEventsForMeet?meetId=X` → populates event dropdown
2. **Event selection** → AJAX `GET /Admin/Performances/GetAthletesForMeetAndEvent?meetId=X&eventId=Y` → populates athlete dropdowns, shows relay vs. individual section

**Relay slots:** 4 `<select name="RelayAthleteIds[@i]">` elements are always rendered. Slots beyond `EventAthleteCount` are hidden via `display:none` but still POST (they submit empty string `""`).

**Field vs. running detection** (both Razor and JS):
```js
var isFieldEvent = eventTypeStr.indexOf('Field') >= 0 ||
                   eventTypeStr.indexOf('Jump') >= 0 ||
                   eventTypeStr.indexOf('Throw') >= 0;
```
Field events show a distance input; running events show a time input.

**ModelState clearing for RelayAthleteIds:** The POST controller **unconditionally** removes all `RelayAthleteIds.*` model state keys before checking `ModelState.IsValid`, because hidden slots produce type-conversion errors (`"" → int`) for all relay types (not just individual events). Non-positive IDs are then filtered from the list before relay athlete insert.

---

## Database Tables (inferred from SQL)

| Table | Notes |
|---|---|
| `Seasons` | Added `ScoringEnabled BIT` |
| `Meets` | FK to Seasons, Locations; added `MeetType SMALLINT`, `ScoringTemplateId INT NULL` |
| `Locations` | |
| `Events` | Computed column `IsLegacy` (races in yards). Includes SortOrder, EventCategorySortOrder, AthleteCount, Gender (1/2/3), EventKey |
| `Athletes` | |
| `Performances` | AthleteId nullable (null = relay); SortedAthleteHash nullable |
| `PerformanceAthletes` | Junction: PerformanceId, AthleteId |
| `Leaderboards` | All-time rankings, rebuilt by `sp_RebuildLeaderboards` |
| `RunningRelayEvents` | Separate table for running relay event definitions: Id (UNIQUEIDENTIFIER), Name, Gender (INT), SortOrder, Environment (INT), Deleted (BIT), DateCreated, DateUpdated, DateDeleted |
| `ScoringTemplates` | Id, Name, IsBuiltIn; soft-deleted. Built-in template "Dual Meet (5-3-1)" seeded |
| `ScoringTemplatePlaces` | Id, ScoringTemplateId, Place, Points; unique per (template, place) |
| `MeetParticipants` | Id, MeetId, SchoolName, SortOrder; soft-deleted |
| `MeetEventScoringOverrides` | Id, MeetId, EventId, ScoringTemplateId; per-event template override |
| `MeetEntries` | Id, MeetId, EventId, AthleteId? (null=relay), PerformanceId? (null until result); soft-deleted |
| `MeetEntryAthletes` | Junction: MeetEntryId, AthleteId (relay team members) |
| `MeetPlacings` | Id, MeetId, PerformanceId, MeetParticipantId? (null=invitational), Place, FullPoints, SplitPoints; two filtered UNIQUE indexes |
| `MeetSources` | Id, MeetId, SortOrder, Publication, PublishedOn, Page, Headline, Covers, Url, HeldBy, ImagePath, ImageWidth, ImageHeight |
| `PerformancePercentiles` | PerformanceId (PK/FK → Performances), Percentile (TINYINT, 1-100). One row per performance (individual **and** relay) — every mark ever recorded, not just top-10. Rebuilt by `sp_RebuildLeaderboards`. |
| `EventStatistics` | EventId (PK/FK → Events), MedianValue, Q1Value, Q3Value (FLOAT, nullable), EventMarkCount (INT, always populated). Median/Q1/Q3 are NULL when `EventMarkCount < 10`. Rebuilt by `sp_RebuildLeaderboards`. |

`sp_RebuildLeaderboards` is a stored procedure that recalculates all leaderboard rankings and resets/recalculates `PersonalBest`, `SeasonBest`, and `SchoolRecord` flags on `Performances`. It is called after every performance insert, update, or delete. It does **not** filter by gender, so Mixed relay performances are ranked alongside Boys/Girls relay performances within their own event. `SchoolRecord` and `PersonalBest`/`SeasonBest` flags are only set for individual performances (`AthleteId IS NOT NULL`); relay rows keep these flags at 0 and use `AllTimeRank = 1` as the SR proxy instead.

It also rebuilds `PerformancePercentiles` (percentile per performance, 1-100, scoped strictly to `EventId`) and `EventStatistics` (median/Q1/Q3/mark count per `EventId`), in the same transaction. Unlike the flags above, percentile applies equally to individual **and** relay performances — no `AthleteId IS NOT NULL` filter, because the population is already correctly scoped by `EventId` (see `UQ_Events_EventKey_Gender_Environment`). See BRAIN.md for the full design rationale (tie handling, single-mark edge case, why a new table instead of widening `Leaderboards`).

---

## UI / Theming

- **Tailwind CSS v4** with dark mode support via `dark:` variants throughout.
- **Redesigned public pages (December 2026).** A redesigned page sets `ViewData["Redesigned"] = true` and uses `wwwroot/css/track.css` (`ct-` classes, hand-written, no build step, colours as `--ct-*` variables with a `.dark` set). Other pages keep Tailwind inside the new header. Phone layout starts below 760px for `ct-` styles and 640px for the old ones.
- Header, phone tabs and search markup are in `_MainNavigation.cshtml`; behaviour is in `search.js`. The nav has Athletes, Records (`/events`) and Meets. Seasons highlights Meets and is reached from the "All seasons" link on `/meets`; keep that link, the static export depends on it.
- Dark mode toggled by `_DarkModeToggle.cshtml` partial, in the footer.
- **Printing** (the print block at the end of `track.css`): always light, wide layout, no controls, and only what is chosen on screen (team, season, event, open lists). Browsers leave backgrounds out, so anything drawn with one needs a border there. Dark rules and phone breakpoints say `screen` for this reason: keep that on new ones, because paper is narrower than 760px. A label that lives only in a button needs a `.ct-print` heading. Check in Safari too: it cuts rows in half inside a grid, so print uses floats.
- **Outdoor before indoor**, everywhere both are listed.
- Meets are displayed **oldest-first (ascending by date)** on the Season Details page, and by month with the newest first on `/meets`.
- Relay athlete names are displayed separated by ` / ` (with spaces) in inline lists — not bullet points.

---

## Meet Participants, Entries, Placings & Season Scoring

### Pre-meet entry flow (admin)
1. Admin creates meets with `MeetType` (Dual/DoubleDual/Invitational) and optional opponent school names.
2. At `/Admin/MeetEntries?meetId=X`: admin adds `MeetEntry` rows (athlete + event) before the meet. Athletes who exceed the 4-event limit are flagged but not blocked.
3. After the meet: admin clicks "Enter Result" per entry → creates `Performance` + `PerformanceAthletes` + links `PerformanceId` on `MeetEntry` + creates `MeetPlacing` row(s) (one per opponent for Dual/DoubleDual, one overall for Invitational).

### Scoring templates
- Dual and DoubleDual meets are **always auto-assigned** the built-in "Dual Meet (5-3-1)" template. The template picker is only shown for Invitational meets in the Create/Edit form.
- `GetTemplatePointsAsync` lookup order: event-level override → meet default → 0 (out of range, silently).

### Relay points
Two pre-computed columns on `MeetPlacings`:
- `FullPoints` — each relay member gets the full template points (e.g., 5 pts for 1st, times 4 members = 20 total across the team)
- `SplitPoints` — `FullPoints / AthleteCount` (so the team gets 5 pts total)
Both are stored; the season scoring page provides a toggle to choose which to display.

### MeetPlacings uniqueness
- Per-opponent (Dual/DoubleDual): `UNIQUE (PerformanceId, MeetParticipantId) WHERE MeetParticipantId IS NOT NULL`
- Invitational overall: `UNIQUE (PerformanceId) WHERE MeetParticipantId IS NULL`
SQL Server's NULL != NULL behavior in unique indexes means these two filtered indexes correctly cover both cases.

### Season scoring page (`/seasons/{name}/scoring`)
- Gated by `Season.ScoringEnabled = true`. Returns 404 otherwise.
- Served by `SeasonsController.Scoring` → `IScoringService.GetSeasonScoringAsync`.
- `ScoringService` iterates `ScoringDataDto` rows (one per athlete per placing, relay expanded per member). Accumulates separate Full/Split totals for Running/Field, Individual/Relay, and per-`EventCategory`. Result is two sorted lists: `Boys` and `Girls`.
- View: `Views/Seasons/Scoring.cshtml` + `Views/Seasons/_ScoringGenderPanel.cshtml` partial. 4 sub-tabs per gender: Total, Running vs Field, Individual vs Relay, By Category. Full/Split toggle uses `data-full` / `data-split` attributes driven by JavaScript.

### Placings on the meet page
See "Meets List and Meet Pages". A placing with an `OpponentSchoolName` is a place against that school only, so at a double dual it is always worded "2nd against Norton", even when it is the only place on file. "Best of the day" does not count it as a win.

---

## MeetScore

A 0-100 quality score per meet, **computed on read** (no stored column) by the pure static `CloverleafTrack.Services/MeetScoreCalculator.cs`. `MeetService.GetMeetScoresAsync` calls `IMeetRepository.GetMeetScoreMarksAsync()` (one query: every performance + meet date/level, season start, percentile, `EventStatistics.EventMarkCount`) and scores **all** meets together — PR detection needs full history — then looks up the requested meet(s). Surfaced as `MeetScoreViewModel` on `MeetDetailsViewModel.MeetScore` ("How strong a meet was it?" on the meet page). `/meets` does not show it.

- **Peak** (45%) = mean of the top 5 `PerformancePercentiles` in the meet. **Depth** (25%) = mean of the top 40 athlete-event bests (relay perf counts once). Both ignore marks with no percentile or whose event has `EventMarkCount < 10`.
- **Improvement** (30%) = `50 + 100*(PRs - Expected)/(Eligible + 10)`, clamped 0-100. Individuals only. PR = meet's best beats best from strictly earlier-dated meets (complete-era marks only). Expected uses the empirical PR rate per prior-meet count (buckets 1..6+), derived from the data each call. Never uses `PersonalBest`/`SeasonBest` flags.
- **Basis** (`MeetScoreBasis`): `Full` (above); `PeakOnly` for meets in seasons starting before 2020-12-01 (scoring-only data; shown with `*`, not comparable); `ImprovementOnly` for `MeetLevel.JV` in the complete era.
- **Minimum size, otherwise no score** (the meet shows no badge): `Full` needs >= 15 athlete-event bests (`MinUnitsForFull`); `PeakOnly` needs >= 5 scorable marks; `ImprovementOnly` needs >= 10 eligible athlete-events. Without this, a state meet with 4 elite qualifiers averages to a near-perfect score. Constants live on `MeetScoreCalculator`.
- No school-record bonus (deliberate — see BRAIN.md [C45]).

---

## Roster Pages: Key Behaviors

`/roster` (`Views/Roster/Index.cshtml`) and `/roster/former` (`Views/Roster/Former.cshtml`), both built by `Services/RosterBuilder.cs` from `AthleteService.GetActiveAthletesGroupedByEventCategoryAsync` / `GetFormerAthletesGroupedByGraduationYearAsync`.

- **One roster, listed by event group** (Sprints, Distance, Hurdles, Jumps, Throws). A person appears in every group they compete in, with that group's event names only. No marks, percentiles or trends, on purpose: those are on the athlete page.
- An event done both indoors and outdoors is listed once. Individual events come before relays, shortest first; field events keep `SortOrder`. People are sorted by last name.
- **Relays go to the group of the people who run them** (`AthleteService.MapRunningRelayCategory`): not by any number in the name. 800M sprint medley and 1600M intermediate medley are Sprints, 2400M intermediate medley is Distance, shuttle hurdles are Hurdles, the 4x100M weight relay is Throws. `RosterBuilderTests` lists every relay on file.
- **Every athlete is a real `<a href>` in the HTML**, and `wwwroot/js/roster.js` only hides and shows. The static export finds athlete pages through these links, so never render either list from JSON. Filters are kept in the URL hash.
- `/roster/former` opens on the latest class to graduate, not the newest class in the list (someone who left the team early has a future class year).

---

## Records Page

**Event URLs are always lowercase** (`PageText.EventHref`). The app ignores case, but the static export saves each page under the address it was linked by and the live site is case-sensitive, so one uppercase link is a second page and old links break.

`/events` (`Views/Leaderboard/Index.cshtml` + `Services/RecordsPageBuilder.cs`, pure and tested): the best mark in every event and relay.

- All four lists (boys/girls, outdoor/indoor) are in the HTML; `records.js` shows one and keeps the choice in the hash (`#team=girls&env=indoor&group=relays`). It opens on Indoor from December to February, by the visitor's clock.
- "New in 2026" marks records from the current season, or from last season until the current one has a record. Once the current season has ended the page calls it last season.
- Two columns on wide screens become one on phones, in `PhoneOrder`. The group buttons are phones only.

---

## Event Page

`/events/{eventKey}` (`Views/Leaderboard/Details.cshtml` + `Services/EventPageBuilder.cs`, pure and tested). One page for individual events, running relays and field event relays.

- **Always all-time, no query strings.** Season, class and "best per person" filter the full list in the browser (`event.js`), so they also work in the static export.
- The record history is worked out from the marks, oldest first; an equalled record is not a new one. With 10 marks or fewer there is one list, "Every mark on file", and no second table.
- **"How it adds up" on field relays is derived**: only the total is stored, so the parts are each person's own mark in that event at the same meet. They are shown only when all are on file and add up to the total.
- A relay team is its set of athletes, whatever order they were entered in.
- **Grades and "on the team" use `ClassYearCalculator.TeamYear` on every page:** the school year (turning over on August 1), or the current season's if that was set up early. The next season is usually added months after the last one ends. "On the team" also needs `IsActive`: some graduates are still flagged active, and some who left are not graduates.
- Meets named "Unknown Meet" have a made-up date, so only the year is shown (`PageText.DateLabel`). `PageText` holds the wording shared by redesigned pages: event names, marks, dates, last names.

---

## Races in Yards

Ohio ran yards until about 1980, and changed event by event: take the distance from the source, never from the year. Each yard race
(`440 Yards`, `Mile`, `120 Yard High Hurdles`, `4x440 Yard Relay` ...) is an `Events` row of its own, added by
`docs/migration_yard_events.sql`. `Services/YardRaces.cs` holds all the rules (pure, tested).

- **Known by name.** `YardRaces.IsYardRace` and the computed column `Events.IsLegacy` use the same rule: the word Yard, Yards or Mile.
  Change both together. An event added on the admin page is covered as long as it's named that way.
- **Never a school record, a top 10 place or a percentile** (Tony, December 29, 2026). `sp_RebuildLeaderboards` and
  `sp_RebuildRecordHistory` leave them out. PRs still work. Pages say "best on file", never "record".
- **The printed time is what's stored.** "About 53.8 for 400M" is worked out when the page is built, by the ratio of the distances. There
  is none for 100 yards (100M is 9% longer), 180 yard low hurdles or 80 yard hurdles.
- A yard time in tenths shows one decimal (`54.1`), through `YardRaces.Time(eventName, seconds)`.
- `/events` lists them last, as "Races in yards". A yard race and the metric race that replaced it link to each other,
  100 yards and 100M too.
- The entry forms and the import offer them only for meets up to 1980. In the import, a bare `100`, `880 relay` or `low hurdles` at such a
  meet means yards; `100M` stays metric.

---

## Results from Old Newspapers

Meets from the 1960s and 1970s, read from scanned papers at the Medina County District Library. Often incomplete, and the page says so.

- **`docs/imports/newspapers/*.txt` is the source**; `scripts/newspaper-sql.py` turns each one into the `.sql` next to it, which adds rows and fills gaps.
  The format and the rules for names are at the top of the first file. A person is added only when a full name is printed somewhere.
  When a paper gives the full name of someone on file with an initial, correct the athlete (Tony, December 30, 2026).
- **An estimated class year moves later by itself** when a new file names that person in a later season; a class year that isn't an estimate never changes.
- Every page the library's search for "cloverleaf track" listed for 1961-1977 has been read (December 31, 2026). The archive answers fast paging with a human check: go
  slowly, a few pages at a time, only while Tony is there to clear it.
- A mistake on the site is corrected in a script of its own that runs before the loads (`1961-1977-corrections.sql`), because a load never changes a mark or a place.
  Each load ends with two lists of where the site and the file differ. The 1962 Elyria district 100 and 220 are always on the second: they came from the OHSAA site.
- An indoor meet has `| indoor` at the end. There are no indoor races in yards, so those go in `Covers`.
- **A place without a mark is `ResultStatus` 5** and needs a `MeetPlacing`. Pages show the place, then "Time not on file". It counts nowhere
  marks count. Someone with only places still has a page (no chart, no career wrap link).
- **An estimated class year** says "Class of 1974 (estimated)", and no grade is worked out from it.
- **`MeetSources`** (paper, date, page, headline, `Covers`, link) is the meet page's "Where these results come from", linked from the line
  under the title. `Covers` says in our own words what was printed and what was left out. `ImagePath` is a clipping in
  `wwwroot/img/clippings` (the last field of a `source` line); it is shown on the page and opens in full on our own site (`clipping.js`), with the
  library link second. The library is
  fine with showing its papers here if they are cited (Tony, December 30, 2026), so never show one without its paper, date, page and link.
- **No school record "at the time" before December 1978** (`sp_RebuildRecordHistory`): too few meets are on file. All-time ranks still count.

---

## Home page

`/` (`Views/Home/Index.cshtml` + `Services/HomePageBuilder.cs`). One layout, two moods:

- **After a meet:** the newest meet with `EntryStatus` 3 and results is the news for 14 days, or 28 while its season has meets to come. A meet up to two days older wins if its news is bigger (record, then top 10 mark, then personal record), so a quiet Sunday does not hide Saturday. A meet with nothing to list also shows the season's records. The headline is a school record, else top 10 marks, else personal records. A record "fell" only if there was an old one; a first mark in an event "was set". Counts and rows come from `MeetPageBuilder`, so they match the meet page.
- **Otherwise:** the headline is the first practice or the next meet, whichever is sooner, over the latest season with results. "Records that fell" is one row per event, longest-standing old record first. "Back this year" (only once the season is over) skips places in events fewer than 10 people have tried, except records, and includes relay records whose whole lineup is back.
- **An empty schedule only means the season is over from June on.** Before that the next meets may just not be entered yet.
- **First practice** is `Season:FirstPractice` (`yyyy-MM-dd`) in `appsettings.json`. **Change it every year.** A past or missing date is not mentioned.
- Never write "today" or "yesterday": the live site is a copy made overnight and read the next day.

## Meets List and Meet Pages

`/meets` (`Views/Meets/Index.cshtml` + `Services/MeetsPageBuilder.cs`) and `/meets/{slug}` (`Views/Meets/Details.cshtml` + `Services/MeetPageBuilder.cs`). Both builders are pure and tested; `MeetService` supplies the data.

- **Indoor and outdoor are kept apart** in every season that has both (`MeetsPageBuilder.Half`): indoor first while any indoor meet is still to come, otherwise outdoor first.
- **Everything is in the HTML.** `views.js` shows one season (or team) at a time and keeps the choice in the URL hash (`/meets#2024-2025`, `/meets/{slug}#boys`), so Back works and the static export needs no query strings.
- **`Meet.MeetType` is not reliable**: `Dual` is the default, so older invitationals have it. A team result is read by what the row holds (`IsDualStyle`: an opponent or an opponent score), not by the type.
- **Personal record counts are hidden before the 2020-21 season** (`MeetScoreCalculator.IsCompleteEra`): the older data is patchy and inflates them.
- **School records**: a season counts events whose record fell, as the season wrap does. A meet counts marks, so a season's meets can add up to more. "School record then" means it has been broken since.
- **Relay all-time places** come from `GetRelayRanksForMeetAsync` (best mark per set of athletes, as on the event page), because `Leaderboards` only holds rank 1 for relays.
- "Best of the day" never cuts a school record. It is left out for a single result and for an "Unknown Meet", which also shows no date.
- **A gap between two times is `PageText.TimeGap`**: "0.57 seconds", or "1:02.69" from a minute up. Never print it as a clock time.
- **Every length is `PageText.Distance`**, a mark or a gain: feet, a dash, then inches with two digits and two decimals (`18-03.50`, `0-10.50`, `102-07.00`). No quote marks anywhere. Only chart axis ticks drop the decimals. The entry forms and the import still read the old `18' 3.5"`. Recaps written before this keep the old style in the database; `PageText.StandardDistances` changes it when they are shown or checked.
- **Times are rounded, never cut** (`PageText.Time`). 104.73 can be stored as 104.72999999999999, and `TimeSpan` formatting printed 1:44.72.

---

## Seasons and the Season Wrap

`SeasonsPageBuilder` (`/seasons`) and `SeasonWrapPageBuilder` (the wrap) word the pages; both are pure. The wrap's numbers come from `SeasonWrapCalculator`, which the poster, the share card and the written recap's fact sheet also read, so a change there changes all four.

- **A season has one page at two addresses.** `/seasons/{name}` used to be a page of its own; it now serves the wrap, with the canonical link on `/wrap` (on the season page itself until it has results: `SeasonWrapViewModel.CanonicalUrl`), because old links must keep working and the static site can't redirect. The season card on `/meets` is the only link to the short address, which is what keeps it in the export: don't point it at `/wrap`. New links go to `/wrap`.
- **Counts match the Meets page**: meets come from the meets index (a meet with no marks still counts), school records are events whose record was broken that season even if it has been broken since.
- **The summary sentence** is built from the best outdoor OHSAA State place (top 8), the longest-standing record broken (10 years or more, else how many records), and how many set a personal record. Indoor State and "Kent State"/"Ohio State" meets never count as State.
- **Before 2020-21** the page says only some results are on file, counts marks instead of personal records, and has no jumps.
- **"Set" and "broken" are different.** The first mark on file in an event is a school record too, but it broke nothing (`SeasonWrapMarkDto.BrokeRecord`). That is most of the records in the late 1980s and half of 2002-03.
- **Athletes** includes people who only ran relays, matched by name.
- "Show N more" is a `<details>`, so every season is in the HTML.
- The scoring page still has the old look.

---

## Data Quality Report

`/Admin/DataQuality` (`DataQualityReportBuilder`, pure and tested; one query in `DataQualityRepository`). Worked out each time it is opened. It checks: results after June 30 of the class year, relays more than 25% outside the middle half of their event's marks (events with 8 or more), the wrong gender for the event, the same result twice, a better mark with a worse place, and approved season recaps with `SummaryFactCheck` problems (meet and athlete recaps are not public, so they are left out).

- **It never fixes anything, and a finding may be right.** 4x400M relays between 7:00 and 8:30 are the fun "4x4" relays at duals: real, never listed, and they count as personal records like any other mark (Tony, December 27, 2026).
- Places come from the final, so a finalist is compared by the time in the final (`PerformanceRounds`), not a faster prelim. A finalist and someone with no final on file are not compared.

---

## Meet Schedule Calendar File

`/meets/schedule.ics` (`MeetsController.Schedule` + `Services/MeetCalendarBuilder.cs`): upcoming meets as all-day events, to import once. It is a snapshot on purpose, so no `webcal:` link and no refresh hints. A place that is still "Unknown Location" is left out. A two-day meet is on the schedule as two meets, the first named "… Day 1"; its results go on the last day, and only the last day is counted (`MeetsPageBuilder.CountMeets`). Schedules are loaded with a script like `docs/imports/2027-schedule.sql`. From 2027 on, meets use the name on athletic.net; earlier meets keep theirs, because the name is the page address. Meets are picked by date, not by current season. With no upcoming meets the route is 404 and `/meets` hides the link. Practices are not included: the site has no practice schedule.

---

## Roster Details Page — Key Behaviors

(`Views/Roster/Details.cshtml` + `AthleteService.GetAthleteDetailsAsync` + `Services/AthletePageBuilder.cs`)

- `AthleteDetailsViewModel` is still the data for the page, share card, wrap and AI summary. `AthletePageBuilder` (pure, tested) turns it into `AthletePageViewModel`, which only this page uses.
- **Relays count as much as individual events**: same hero, same event buttons, same lists. Hero marks are school records first, then the events done at the most meets.
- **Every event has a button and an "all N meets" table**, including one-mark and indoor events and DQ/NM/NH results. Those tables are the athlete's full history (the old season tabs are gone), so never drop an event from them. "Meet by meet" below shows the latest season only.
- **Chart** (`ProgressChartBuilder`, `_ProgressChart.cshtml`, `progress.js`): one dot per meet at the best mark that day. Bigger numbers are higher, so faster times sit LOWER. The server draws a wide and a narrow SVG and CSS shows one. The older `CareerChartGeometry` and `CareerCharts` are no longer drawn anywhere; only the AI summary fact sheet still reads their first and best marks.
- An attempt saved as `IsPass` shows as a dash meaning "mark not recorded". It is not a foul. In high jump and pole vault bars, `P` is a real pass.
- `Leaderboards` only holds rank 1 for relays, so relays never show "2nd all-time".
- The "Career wrap" row is the only link to `/roster/{slug}/wrap`; the static export needs it.

### Career wrap (`/roster/{slug}/wrap`)

- `AthleteWrapPageBuilder` (pure) words the page. Numbers come from `AthleteWrapCalculator`, which the poster also reads; the bests are the athlete page's own lists, five each but never fewer than all the school records and all-time top 10 marks.
- "School records held" counts today's records. A season row's "set" counts events whose record was set that season, even if broken since.
- **Personal records are counted from 2020-21 on everywhere** (`AthleteDetailsViewModel.TotalPRs`): athlete page, wrap and poster. A career entirely before then counts marks instead.
- "in N seasons" after an improvement is the span of that improvement, not of the career.
- An improvement compares two different meets, never a prelim and its final, and skips an "Unknown Meet" in the same year (its date is made up).
- No charts: they are on the athlete page.

---

## SEO / Open Graph / JSON-LD

Every public page (not the admin area, which has its own `_Layout.cshtml`) renders a data-derived `<meta name="description">`, Open Graph + Twitter Card tags, and schema.org JSON-LD.

- **All absolute SEO URLs (canonical, og:url, og:image, twitter:image, JSON-LD, `/sitemap.xml`) come from `ISeoUrlBuilder` (`Web/Utilities/SeoUrlBuilder.cs`), never from `Request.Host`** — the public site is a static export crawled from an internal host, so the request host is wrong in production. Configured by the `Seo` section of `appsettings.json` (`CanonicalBaseUrl`, `HtmlExtension`); injected into all views via `_ViewImports.cshtml` as `SeoUrls`. Routing uses `LowercaseUrls = true`. See BRAIN.md [C44].
- `CloverleafTrack.ViewModels/Shared/SeoMetadataViewModel.cs` — `Description`, `CanonicalPath` (defaults to the current request path), `OgType`, `ImagePath` (root-relative path of the page's share card; defaults to `/cards/home.png`), `Breadcrumbs`, `JsonLdBlocks` (pre-serialized JSON strings).
- **Share cards** (`og:image`, 1200x630 PNG): `/roster/{slug}/card.png`, `/meets/{slug}/card.png`, `/events/{eventKey}/card.png`, `/seasons/{name}/card.png`, and `/cards/{home|roster|events|meets|seasons}.png`. `Web/ShareCards/ShareCardFactory.cs` picks the text from the page's view model; `ShareCard.ToPng()` draws it with QuestPDF in the site's light-mode colors (keep them in step with the top of `track.css`); the green pill is only for records and all-time ranks. Not cached in the app on purpose: the static export is the cache. PR counts lead a meet or season card only from 2020-21 on. (issue #46)
- `CloverleafTrack.Web/Utilities/SeoHelper.cs` — `Truncate` (word-boundary-safe, ~160 char budget) and JSON-LD builders (`BuildOrganizationJsonLd`, `BuildPersonJsonLd`, `BuildSportsEventJsonLd`, `BuildBreadcrumbJsonLd`), built on `Dictionary<string, object?>` so `"@type"`/`"@context"` keys serialize correctly.
- Each Details/Index view sets `ViewData["Seo"] = new SeoMetadataViewModel {...}` from data already on its own ViewModel (same convention as `ViewData["Title"]`); `Views/Shared/_Layout.cshtml` renders `Views/Shared/_SeoMetadata.cshtml` once in `<head>`, which reads `ViewData["Seo"]` and falls back to a generic sitewide description when a page hasn't set one.
- `Controllers/SitemapController.cs` serves `GET /sitemap.xml` by reusing `ISearchService.GetSearchIndexAsync()` (athletes/meets/events) + `ISeasonService.GetSeasonCardsAsync()` — no new repository methods. `wwwroot/robots.txt` points at it with a hard-coded production domain (robots.txt can't be templated per-environment).

---

## Testing

**Framework:** xUnit 2.x + Moq + FluentAssertions. Tests live in `CloverleafTrack.Tests/Unit/`.

```
CloverleafTrack.Tests/Unit/
├── DataAccess/
│   └── PercentileMathTests.cs      — percentile/median/Q1/Q3 algorithm spec (mirrors sp_RebuildLeaderboards SQL; see CloverleafTrack.Tests/TestSupport/PercentileMath.cs)
├── Models/
│   └── MeetTests.cs                — Slug generation, ResultsUrl format
├── Services/
│   ├── AthleteServiceTests.cs      — GetAthleteDetailsAsync, roster grouping, PR/SR logic
│   ├── LeaderboardServiceTests.cs  — gender/env partitioning, category grouping, which data the event page asks for
│   ├── MeetServiceTests.cs         — meet details, event ordering, meets index grouping
│   └── SeasonServiceTests.cs       — current season resolution, missing season exception
├── Utilities/
│   └── PerformanceFormatHelperTests.cs — ParseTime, FormatTime, ParseDistance, FormatDistance, round-trips
└── ViewModels/
    ├── Admin/
    │   ├── AdminPerformanceOptionViewModelTests.cs — AthleteOptionViewModel, EventOptionViewModel, MeetOptionViewModel DisplayText/CategoryName
    │   ├── LocationOptionViewModelTests.cs          — conditional DisplayText (city+state vs. name-only)
    │   └── SeasonProgressViewModelTests.cs          — PercentComplete integer division + zero guard
    ├── Athletes/
    │   └── IndividualPerformanceViewModelTests.cs   — IsRelay, RelayMembers parsing (also covers PersonalRecordViewModel)
    ├── Leaderboard/
    │   └── LeaderboardEventViewModelTests.cs        — RelayMembers (IsNullOrEmpty guard), AthleteFullName
    └── Seasons/
        └── (none: the season pages are tested through SeasonsPageBuilderTests and SeasonWrapPageBuilderTests)
```

**Conventions:**
- All service tests mock repository interfaces — no real DB.
- `GetCurrentSeasonAsync()` returns `EndDate.Year`, not the season `Id` — assert accordingly.
- Relay `PersonalBest` and `SchoolRecord` flags are unreliable — tests verify the service uses best-per-event and `AllTimeRank == 1` instead.
- `FormatDistance` is `PageText.Distance` (`"19-04.00"`) — round-trip test input also covers the old `19'4` style, which the parser still reads.
- `SlugHelper` keeps periods but strips apostrophes — tests for slug behavior use apostrophes as the special-char example, not periods.
- `SeasonProgressViewModel.PercentComplete` uses integer division (truncates, not rounds) — tests explicitly cover 1/3 and 2/3 cases.
- Run with: `dotnet test CloverleafTrack.Tests/CloverleafTrack.Tests.csproj`
- Every pull request runs them on GitHub (`.github/workflows/test.yml`). On Tony's Windows PC, Smart App Control often blocks a freshly built DLL (0x800711C7): read the result there instead, and leave the control on.

See `docs/testing.md` for full test strategy and coverage details.

---

## Development Setup

- **Database:** SQL Server. Connection string in `appsettings.json` under key `DefaultConnection`.
- **Docker:** `compose.yaml` builds and runs the web container from `CloverleafTrack.Web/Dockerfile`.
- **CSS build:** `npm` / `pnpm` + PostCSS. Run `pnpm install` then the Tailwind watch/build script before working on styles.
- **Session:** In-memory distributed session, 30-minute timeout. Used by `PerformancesController` to persist selected meet/event across page loads (`PerformanceEntry_MeetId`, `PerformanceEntry_EventId`).

---

## Conventions & Patterns to Follow

- **Never** add EF Core — this repo uses Dapper exclusively.
- **Never** query DB from a Razor view or ViewModel.
- Add ordering logic in the **service or repository layer**, not in views (exception: `Details.cshtml` meet list, which applies `OrderBy` in-view because the ViewModel list is reused).
- All new repositories must implement a corresponding interface in `DataAccess/Interfaces/`.
- Use `PerformanceFormatHelper` (in `Web/Utilities/`) for time/distance parsing and formatting — do not add new inline parse logic.
- Relay performances: always set `AthleteId = null` on the `Performance` row and insert athlete rows into `PerformanceAthletes`.
- Always call `sp_RebuildLeaderboards` after any performance insert/update/delete.
- Slugs are generated at runtime via `SlugHelper` — do not store them in the DB.
- Do not rely on `PersonalBest` or `SchoolRecord` flags on relay performances — use best-per-event logic and `AllTimeRank == 1` respectively.
- Do not use `p.SchoolRecord` to determine whether a performance is *currently* the school record — it is a stale snapshot and is not cleared when a newer record supersedes it. Always use `AllTimeRank = 1` from the Leaderboards table for current school record status.
- Relay athlete name display: always join with ` / ` separator in inline contexts, never individual bullet spans.
- For placing/scoring: use `FullPoints` / `SplitPoints` from `MeetPlacings` — do not recompute points in application code. `GetTemplatePointsAsync` handles the resolution chain.
- `MeetEntry.AthleteId` is NULL for relay entries. Relay athletes are in `MeetEntryAthletes`. The 4-event limit check uses `GetAthleteEventCountForMeetAsync` which counts both individual entries and relay team memberships via UNION ALL.
- When adding new DI registrations to `Program.cs`, follow the existing grouping: public repos first, then admin repos, then services.

---

## Active Gotchas

Curated traps that still apply. A `[C#]` citation points to the full story in `BRAIN.md` (archive); newer ones cite an issue or PR. When a gotcha stops being true, delete it here.

**Data & SQL**
- Never save a yard time as the metric event. `BOYS_OUTDOOR_180M_LOW_HURDLES` is the 180 yard race; its key keeps the old name because the static site can't redirect. (PR #166)
- `AllTimeRank` and `Percentile` on `Performance` are C#-only properties, `null` unless the query adds the `Leaderboards` / `PerformancePercentiles` subquery or join. In Dapper multi-mapping the subquery column must sit **after `p.*` and before the next model's `Id` split column**, or it maps to the wrong type. `null` does not mean "no data". [C22, C24, C31]
- Never combine `m.*` with a hand-written `GROUP BY` column list on `Meets` (or any table that gains columns): adding `MeetLevel` / `OfficialResultsUrl` silently broke every season page with a 500. Use subqueries for counts. [C125]
- `p.SchoolRecord`, and relay `PersonalBest`, are stale/unreliable — use `AllTimeRank == 1` and best-per-event. `sp_RebuildLeaderboards` fully truncates and rebuilds `Leaderboards`, `PerformancePercentiles`, `EventStatistics`; never update them incrementally. [C8, C9, C17, C19, C31]
- `AthleteRepository` UNION ALL: both branches must select `SeasonStartDate` (outer ORDER BY needs it). [C7]
- `SaveAttemptSeriesAsync` is delete-then-insert for the whole series — never pass a partial series. `IsFieldEventType` (controller) intentionally differs from the JS/Razor `isFieldEvent` toggle (excludes `FieldRelay`). [C32]
- `PerformanceBars` is display-only too (same rule as rounds/attempts): the counting mark stays `Performances.DistanceInches` = highest cleared bar. Scorer sheets sometimes use the inverted notation (X clear, O miss, "O = misses" written on the sheet) — normalise to X miss / O clear before storing. [C60]
- No-mark rows (`ResultStatus <> 0`, both marks NULL) exist now: any **new** query that reads `Performances` for marks, counts, rankings or best-per-athlete must add `AND p.ResultStatus = 0` (or already filter `<mark> IS NOT NULL`); only meet pages, athlete season lists and the 4-event count should see them. `IAdminPerformanceRepository.SaveAttemptSeriesAsync`/`SaveBarsAsync` leave the mark NULL when nothing is valid/cleared. [C67]
- `PerformanceRounds` is display-only: PRs, ranks, percentiles, and scoring still use the one `Performances` row per athlete-event-meet (`TimeSeconds` = best round). Do not add multiple Performance rows per athlete-event-meet. [C55]
- Single-mark events get percentile 100 on purpose; `Tests/TestSupport/PercentileMath.cs` is a test-only mirror of the SQL and must be updated with it. [C31]
- **Read `27.06` on a results page as 27.06, not a hand-timed 27.6**, when the page has ordinary hundredths for other runners. 186 stored times had lost that zero (17.08 saved as 17.80) and were corrected in December 2026 (`docs/lost-zero-times.md`); meets without a results page may still have some. The scripts in `scripts/crawl/` still treat the two as equal, so they hide it. (PR #163)
- **Relay runners: the site wins over the results page.** Tony enters late lineup changes here, and they rarely reach the meet management software. Never change who ran a relay to match MileSplit, athletic.net or a Hy-Tek file, and don't report the difference as an error. (Tony, December 27, 2026; PR #163)
- Test T-SQL changes on Tony's Windows PC with `(localdb)\MSSQLLocalDB`: load `docs/schema.sql` into a throwaway database (add `GO` around `sp_RebuildLeaderboards`), run the script twice, then drop it. Never test against `DefaultConnection`, which is live. (PR #166)
- **Claude runs the SQL on the live database, not Tony** (Tony, December 30, 2026). Use `scripts/run-prod-sql.ps1`: it rehearses the files on the real data and rolls back, and with `-Apply` takes a verified backup and runs them. Tell Tony what will change before applying. Scripts stay idempotent, start with a read-only preview, and keep the old values in comments.

**Routing, SEO & static export**
- Public site is a static export (`ctf` script, not live ASP.NET). Absolute URLs come only from `SeoUrls` (`ISeoUrlBuilder`), never `Request.Host`. Anything not linked from HTML (`/sitemap.xml`, `/img/hero-home.jpg`, `/favicon.ico`) is not exported unless the export script requests it. Season pages (`/seasons`, `/seasons/{name}`, wraps) are public and in the export since [C125] (the nav links to them; this reverses the [C44] exclusion). [C44, C125]
- wget does not follow `og:image`: the root-relative `<link rel="image_src">` in `_SeoMetadata.cshtml` is what gets share cards exported. Don't remove it or make it absolute, and never 404 a card for a page that returns 200. (issue #46)
- An action with an explicit `[HttpGet("...")]` no longer matches the conventional route; legacy redirects are separate actions. `/leaderboard` → `/events`. [C28]
- JSON-LD builders must stay `Dictionary<string, object?>` — `@type`/`@context` can't be C# identifiers. `robots.txt` hard-codes the production domain. [C30]

**Razor & frontend**
- SVG `<text>` inside a Razor code block (`@for`/`@foreach`) is parsed as Razor's `<text>` tag (RZ1023): write it as `@:<text ...>...</text>`. [C123]
- No Node/pnpm on the dev machine: `site.css` may not be rebuildable; check a new view's classes exist in `site.css` or use inline styles. [C123]
- `ScopeValue`-style values interpolated into inline JS must be rebuilt from validated parts, never echoed from the query string (Razor `@` encoding is HTML-safe, not JS-string-safe). [C33]
- Inline `<script>` that touches `window.CtfFilters` must wait for `DOMContentLoaded` (`filters.js` is `defer`). Layout overrides of `window.applyFilters` must load after `filters.js`. [C17, C33, C42]
- Razor: don't nest `@{ }` inside an open code block (RZ1010); don't put tag helpers inside a local `void` function (CS4033) — use an outer `@foreach`. [C22, C38]
- Chart.js in hidden panels: lazy-initialize on first open (0×0 canvas otherwise). `RawValue` goes to the chart as-is; the axis uses `reverse: !isField`, don't negate. [C15, C24]
- Tailwind: new classes only exist after rebuilding `wwwroot/css/site.css` (`pnpm run dev` / build). Stale `site.css` silently drops new classes. [C16, C24, C29]
- Never put a server-rendered URL (`@Url.Action`) inside inline JS (`onclick="window.location='...'"`): the static export's link conversion rewrites `href`s to `.html` but not strings inside scripts, so the click 404s on the live site. Make the row a real `<a>`, or read its own `<a>` `href`. [C87]
- Mobile table→card layouts use flexbox on `<tr>`, never CSS Grid. For layout verification trust CDP-measured `getBoundingClientRect()` over `chrome --headless --screenshot`. [C42]
- Explicit abbreviation maps, not `[..2]` slicing (`Junior`→`Ju` bug). Unit tests don't catch visual/label bugs on charts. [C40, C41]

- `Meets.Date` carries a time of day on 23 meets (e.g. 2024-05-06 16:00:00): never match a meet with `Date = 'YYYY-MM-DD'` (silently finds nothing); use `CAST(Date AS date)`. [C77]

- **Seated (wheelchair) events never score for the team**: `GetTemplatePointsAsync` returns 0 for `Events.Name LIKE 'Seated%'`, `SeasonScoringRepository` excludes them, and the dual-meet import scripts skip them. Any new team-score/points code must exclude them too. [C111]

**Services & tests**
- Athlete wrap ([C126]) is a reshape of `AthleteDetailsViewModel` (no SQL of its own): anything it shows must stay consistent with the athlete page. Since the redesign its PR count is the athlete page's (`TotalPRs`, first-ever marks included), so the two pages and the season wrap agree. [C126]
- Any query that loads `MeetParticipant` must join `Schools` or `SchoolName` is blank (it reads `School.Name`). Bulk writes must not call the per-row repository methods (each rebuilds leaderboards, ~3 s): use `IAdminMeetImportRepository`-style transactions and rebuild once. `docs/schema.sql` is not one runnable batch (no `GO` before most procs). [C122]
- **`SRAtTime` is 1 on the first mark ever on file in an event**, which beat nothing. Anything that says a record "fell" or was "broken", or counts records set over a season or career, must use `BrokeRecord`. Only one meet's chips and count use `SRAtTime` as it is; its summary line says "fell" only when every record there broke one, else "was set". (PR #157)
- **A meet's top 10 and personal record totals are defined once, by the first sentence of the meet page.** Relays count in the top 10, and a debut counts as a personal record (`firstMark` in the fact sheet). The recap's fact sheet must carry those same totals: when it worked out its own, recaps disagreed with the page above them. (PR #157)
- `PRAtTime`/`SRAtTime` need `docs/migration_record_history.sql` applied before deploy; pre-2021 counts are inflated because an athlete's first mark in the DB counts as a PR even when earlier results are missing. [C118]
- `PersonalBest` is current-best only, so it exists mainly for 2025-26; PR counts/chips now come from `PRAtTime` ([C118]) and cover all seasons (inflated before 2021, see above). `AthleteSummaryPrompt` still omits PR counts; revisit before quoting them. School records (`AllTimeRank == 1`) are reliable. [C52, C118]
- AI summaries are written in chat by Opus subagents via the `generate-meet-summary` / `generate-season-summaries` skills (`.claude/skills/`: `generate-meet-summary`, `generate-season-summaries`, `generate-athlete-summary`, `generate-season-summary` for the season wrap text — needs `docs/migration_season_summaries.sql` applied before deploy, and only appears publicly after approval **and** a `ctf` export; [C124]), imported as Drafts, approved by the owner in `/Admin/MeetSummaries`. Bump `MeetSummaryPrompt.Version` when the prompt/fact sheet changes; the model sees only the fact sheet (corrected flags); **only the season wrap shows a written recap.** Meet and athlete recaps stay in the admin area: Tony prefers the short line under the title (`Lede`), which is worked out from the results and cannot go stale (December 2026). Don't put them back on the meet, athlete or career wrap pages, or in their descriptions. Events must be written with site names or links silently fail. The three admin pages compare each Approved text with today's fact sheet (`SummaryFactCheck`: marks, all-time places, records, personal bests, counts) and badge it "Needs regeneration" with the reasons; `List` returns them as `problems`. It reads the usual wordings only, so no badge is not proof. The API path (`ClaudeSummaryTextGenerator`, `Anthropic:ApiKey`) is no longer used by any UI. [C50, C51]
- `LeaderboardService` needs `ISeasonRepository` in test setup; `MeetService` needs `IMeetPlacingRepository` mocked to return an empty list (not null) or `GroupBy` NREs. [C25, C33]
- `GetCurrentSeasonAsync()` returns a year, not an Id. `SeasonProgressViewModel.PercentComplete` truncates by design. [C13, C14]
- `MeetScore` PRs are date-derived and differ from `Meet.PRCount` (flag-based) by design; percentiles drift as the all-time population grows. [C45]

**Cloverleaf Coach (coach/)**
- The Worker trusts the Access email header, so it must only be reachable through the Access-protected custom domain: keep `workers_dev` and `preview_urls` false in `coach/wrangler.jsonc`. `/api/snapshot` is bypassed in Access and guarded by its bearer token instead. [C133]
- Run Node/wrangler in Docker with `node:22-bookworm`, not `-slim` (no CA certificates, so workerd won't start). D1 statements take at most 100 bound parameters; `snapshot.ts` chunks inserts. Changes shown between two marks follow [C129] there too (`formatChange`). [C133]
- Adding a field to the snapshot means changing `CoachSnapshotController`, `src/snapshot.ts`, and a new D1 migration together; bump `version` on both sides if the shape changes incompatibly. [C133]
- Coach pages render with `el()` / `fill()` from `coach/public/js/app.js`; never pass a possibly-null child to the DOM's own `replaceChildren` (it prints "null"). Dates are `YYYY-MM-DD` strings handled in UTC by `dates.js`; don't use `new Date("YYYY-MM-DD")` math in local time. [C134]
- Winter lifting templates and plans are generated from `lifting.js`; 0005 is already applied in production, so a
  template change needs a new migration, and rerunning the plans load overwrites coach edits to those plans. [C140]
- `isChampionshipMeet` must not match bare "state": Kent State and Ohio State host regular indoor meets. Phase suggestions start competition at the first **outdoor** meet and championship at the first post-season meet in the last six weeks. [C134]

**Build & deploy**
- Docker `ARG`s are not inherited across stages; redeclare per stage. The footer no longer shows a build SHA ([C46]); `BuildMetadataHelper` and the `SourceRevisionId` csproj properties are unused leftovers. [C34, C46]
