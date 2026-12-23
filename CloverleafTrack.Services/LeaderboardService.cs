using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.DataAccess.Interfaces;
using CloverleafTrack.Models.Enums;
using CloverleafTrack.Services.Interfaces;
using CloverleafTrack.ViewModels.Leaderboard;
using Environment = CloverleafTrack.Models.Enums.Environment;

namespace CloverleafTrack.Services;

public class LeaderboardService(
    ILeaderboardRepository leaderboardRepository,
    ISeasonRepository seasonRepository) : ILeaderboardService
{
    public async Task<LeaderboardViewModel> GetLeaderboardAsync()
    {
        var all = await leaderboardRepository.GetTopPerformancePerEventAsync();

        return new LeaderboardViewModel
        {
            BoysOutdoor   = BuildEventList(all.Where(p => p.Gender == Gender.Male   && p.Environment == Environment.Outdoor)),
            BoysIndoor    = BuildEventList(all.Where(p => p.Gender == Gender.Male   && p.Environment == Environment.Indoor)),
            GirlsOutdoor  = BuildEventList(all.Where(p => p.Gender == Gender.Female && p.Environment == Environment.Outdoor)),
            GirlsIndoor   = BuildEventList(all.Where(p => p.Gender == Gender.Female && p.Environment == Environment.Indoor)),
            MixedOutdoor  = BuildEventList(all.Where(p => p.Gender == Gender.Mixed  && p.Environment == Environment.Outdoor)),
            MixedIndoor   = BuildEventList(all.Where(p => p.Gender == Gender.Mixed  && p.Environment == Environment.Indoor)),
        };
    }

    public async Task<RecordsPageViewModel> GetRecordsPageAsync() => RecordsPageBuilder.Build(
        await leaderboardRepository.GetTopPerformancePerEventAsync(),
        await seasonRepository.GetAllAsync(),
        DateTime.Today);

    public async Task<EventPageViewModel?> GetEventPageAsync(string eventKey)
    {
        var marks = await leaderboardRepository.GetAllPerformancesForEventAsync(eventKey);
        if (!marks.Any(m => m.TimeSeconds.HasValue || m.DistanceInches.HasValue)) return null;

        var current = (await seasonRepository.GetAllAsync()).FirstOrDefault(s => s.IsCurrentSeason);
        var year = ClassYearCalculator.TeamYear(current, DateTime.Today);
        var data = new EventPageData(marks)
        {
            // None once the school year has moved on: a record from last season was not set by this team.
            CurrentSeasonId = current?.EndDate.Year == year ? current.Id : null,
            CurrentSeasonYear = year
        };
        if (marks.Any(m => m.AthleteId is null))
        {
            var members = await leaderboardRepository.GetRelayMembersForEventAsync(eventKey);
            data = data with
            {
                Members = members,
                MemberMarks = await leaderboardRepository.GetIndividualMarksAsync(EventPageBuilder.RecordAthletes(marks, members)),
                Records = await leaderboardRepository.GetTopPerformancePerEventAsync()
            };
        }

        return EventPageBuilder.Build(data);
    }

    private List<LeaderboardEventViewModel> BuildEventList(IEnumerable<LeaderboardDto> performances)
    {
        return performances
            .OrderBy(p => p.EventSortOrder)
            .Select(p => new LeaderboardEventViewModel
            {
                EventId = p.EventId,
                EventName = p.EventName,
                EventKey = p.EventKey,
                Gender = p.Gender,
                Environment = p.Environment,
                SortOrder = p.EventSortOrder,
                AthleteFirstName = p.AthleteFirstName ?? "",
                AthleteLastName = p.AthleteLastName ?? "",
                RelayName = p.RelayName ?? "",
                Performance = FormatPerformance(p.TimeSeconds, p.DistanceInches),
                MeetDate = p.PerformanceId > 0 ? p.MeetDate : null,
                MeetName = p.MeetName ?? ""
            })
            .ToList();
    }

    private static string FormatPerformance(double? timeSeconds, double? distanceInches)
    {
        if (timeSeconds.HasValue)
        {
            return FormatTime(timeSeconds.Value);
        }
        else if (distanceInches.HasValue)
        {
            return FormatDistance(distanceInches.Value);
        }
        else
        {
            return string.Empty;
        }
    }

    private static string FormatDistance(double inches)
    {
        var feet = Math.Floor(inches / 12);
        var remaining = inches % 12;
        return $"{feet:0}' {remaining:0.##}\"";
    }

    private static string FormatTime(double seconds)
    {
        if (seconds >= 60)
        {
            var minutes = (int)(seconds / 60);
            var remainder = seconds % 60;
            return $"{minutes}:{remainder:00.00}";
        }

        return $"{seconds:0.00}";
    }
}