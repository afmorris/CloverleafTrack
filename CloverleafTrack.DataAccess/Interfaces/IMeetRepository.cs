using CloverleafTrack.DataAccess.Dtos;
using CloverleafTrack.Models;

namespace CloverleafTrack.DataAccess.Interfaces;

public interface IMeetRepository
{
    Task<Meet?> GetMeetBasicInfoBySlugAsync(string slug);
    Task<List<MeetPerformanceDto>> GetPerformancesForMeetAsync(int meetId);
    Task<List<Meet>> GetAllMeetsWithStatsAsync();

    /// <summary>How many events had their school record broken in each season, by season id. One event can be broken several times.</summary>
    Task<Dictionary<int, int>> GetRecordEventCountsBySeasonAsync();

    Task<int> GetUniqueAthleteCountForMeetAsync(int meetId);

    /// <summary>All-time place, 1 to 10, of each relay result at the meet that is its lineup's best, by performance id.</summary>
    Task<Dictionary<int, int>> GetRelayRanksForMeetAsync(int meetId);

    Task<List<MeetParticipant>> GetParticipantsForMeetAsync(int meetId);
    Task<List<MeetTeamResult>> GetTeamResultsForMeetsAsync(List<int> meetIds);
    Task<List<MeetSource>> GetSourcesForMeetAsync(int meetId);

    /// <summary>Every performance in the database with the meet/season/percentile context MeetScore needs (history is required to detect PRs).</summary>
    Task<List<MeetScoreMark>> GetMeetScoreMarksAsync();
}