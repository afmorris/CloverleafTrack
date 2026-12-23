using CloverleafTrack.ViewModels.Leaderboard;

namespace CloverleafTrack.Services.Interfaces;

public interface ILeaderboardService
{
    /// <summary>The best mark in each event, for the search index.</summary>
    Task<LeaderboardViewModel> GetLeaderboardAsync();

    /// <summary>The school records page.</summary>
    Task<RecordsPageViewModel> GetRecordsPageAsync();

    /// <summary>One event's page, all-time. Null when the event has no marks.</summary>
    Task<EventPageViewModel?> GetEventPageAsync(string eventKey);
}
