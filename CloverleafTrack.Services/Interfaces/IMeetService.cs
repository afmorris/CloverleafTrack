using CloverleafTrack.Models;
using CloverleafTrack.ViewModels.Meets;

namespace CloverleafTrack.Services.Interfaces;

public interface IMeetService
{
    public Task<MeetsIndexViewModel> GetMeetsIndexAsync();
    public Task<MeetDetailsViewModel?> GetMeetDetailsAsync(string slug);

    /// <summary>Meets today or later, for the calendar file.</summary>
    public Task<List<Meet>> GetUpcomingMeetsAsync(DateTime today);

    /// <summary>MeetScore for every meet, keyed by meet id (always computed for all meets together; see MeetScoreCalculator).</summary>
    public Task<Dictionary<int, MeetScoreViewModel>> GetMeetScoresAsync();
}