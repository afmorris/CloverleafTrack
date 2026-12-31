using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services.Interfaces;

namespace CloverleafTrack.Services;

public class SearchService(
    IAthleteService athleteService,
    IMeetService meetService,
    ILeaderboardService leaderboardService,
    ISeasonService seasonService) : ISearchService
{
    public async Task<List<SearchRecord>> GetSearchIndexAsync()
    {
        var records = new List<SearchRecord>();
        var currentSeason = await seasonService.GetCurrentSeasonAsync();

        var activeAthletes = await athleteService.GetActiveAthletesAsync(currentSeason);
        var formerAthletes = await athleteService.GetGraduatedAthletesAsync(currentSeason);

        foreach (var athlete in activeAthletes.Concat(formerAthletes))
        {
            var genderText = GetGenderLabel(athlete.Gender);
            records.Add(new SearchRecord(
                "athlete",
                athlete.FullName,
                $"Class of {athlete.GraduationYear}{(athlete.GraduationYearIsEstimate ? " (estimated)" : "")} · {genderText}",
                $"/roster/{athlete.AthleteSlug}"));
        }

        var meetsIndex = await meetService.GetMeetsIndexAsync();
        foreach (var season in meetsIndex.Seasons)
        {
            foreach (var meet in season.Meets)
            {
                var sublabel = meet.Date.ToString("MMM d, yyyy");
                if (MeetsPageBuilder.IsKnownPlace(meet.LocationCity))
                    sublabel += $" · {meet.LocationCity}, {meet.LocationState}";
                else if (MeetsPageBuilder.IsKnownPlace(meet.LocationName))
                    sublabel += $" · {meet.LocationName}";

                records.Add(new SearchRecord("meet", meet.Name, sublabel, $"/meets/{meet.Slug}"));
            }
        }

        var leaderboard = await leaderboardService.GetLeaderboardAsync();
        var allSections = new[]
        {
            (leaderboard.BoysOutdoor,   "Boys",  "Outdoor"),
            (leaderboard.BoysIndoor,    "Boys",  "Indoor"),
            (leaderboard.GirlsOutdoor,  "Girls", "Outdoor"),
            (leaderboard.GirlsIndoor,   "Girls", "Indoor"),
            (leaderboard.MixedOutdoor,  "Mixed", "Outdoor"),
            (leaderboard.MixedIndoor,   "Mixed", "Indoor"),
        };

        foreach (var (events, gender, env) in allSections)
        {
            foreach (var evt in events.Where(e => !string.IsNullOrEmpty(e.Performance)))
            {
                var holder = string.IsNullOrWhiteSpace(evt.AthleteFullName?.Trim())
                    ? evt.Performance
                    : $"{evt.AthleteFullName} · {evt.Performance}";

                records.Add(new SearchRecord(
                    "event",
                    $"{gender} {evt.EventName} ({env})",
                    holder,
                    $"/events/{evt.EventKey.ToLower()}"));
            }
        }

        foreach (var season in await seasonService.GetSeasonNamesWithResultsAsync())
        {
            records.Add(new SearchRecord("season", $"{season} season", "Season summary", $"/seasons/{Uri.EscapeDataString(season)}/wrap"));
        }

        return records;
    }

    private static string GetGenderLabel(Gender gender) => gender switch
    {
        Gender.Male => "Boys",
        Gender.Female => "Girls",
        Gender.Mixed => "Mixed",
        _ => "Unknown"
    };
}
