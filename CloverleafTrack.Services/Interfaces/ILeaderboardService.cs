using CloverleafTrack.ViewModels.Leaderboard;

namespace CloverleafTrack.Services.Interfaces;

public interface ILeaderboardService
{
    Task<LeaderboardViewModel> GetLeaderboardAsync();

    /// <summary>One event's page, all-time. Null when the event has no marks.</summary>
    Task<EventPageViewModel?> GetEventPageAsync(string eventKey);
}
