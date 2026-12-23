using CloverleafTrack.DataAccess.Dtos;

namespace CloverleafTrack.DataAccess.Interfaces;

public interface ILeaderboardRepository
{
    Task<List<LeaderboardDto>> GetTopPerformancePerEventAsync();

    /// <summary>Every mark on file for one event, best first.</summary>
    Task<List<LeaderboardPerformanceDto>> GetAllPerformancesForEventAsync(string eventKey);

    /// <summary>Who was in each relay for one event, in the order they were entered.</summary>
    Task<List<RelayMemberDto>> GetRelayMembersForEventAsync(string eventKey);

    /// <summary>Every individual mark by these athletes, in any event.</summary>
    Task<List<IndividualMarkDto>> GetIndividualMarksAsync(IReadOnlyCollection<int> athleteIds);
}
