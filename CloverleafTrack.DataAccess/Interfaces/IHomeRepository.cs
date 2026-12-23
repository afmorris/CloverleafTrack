using CloverleafTrack.DataAccess.Dtos;

namespace CloverleafTrack.DataAccess.Interfaces;

public interface IHomeRepository
{
    Task<LatestMeetDto?> GetLatestMeetAsync(DateTime today);

    /// <summary>Every time a school record was broken in the season, oldest first.</summary>
    Task<List<RecordBreakDto>> GetRecordBreaksAsync(string seasonName);

    /// <param name="graduatingYear">The year this school year's seniors graduate. Some graduates are still flagged active.</param>
    Task<List<ReturningMarkDto>> GetReturningTopTenAsync(int graduatingYear);
}
