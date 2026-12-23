using CloverleafTrack.Models.Enums;
using CloverleafTrack.ViewModels;
using CloverleafTrack.ViewModels.Athletes;

namespace CloverleafTrack.Services.Interfaces
{
    public interface IAthleteService
    {
        Task<List<AthleteViewModel>> GetActiveAthletesAsync(int currentSeason);
        Task<List<AthleteViewModel>> GetGraduatedAthletesAsync(int currentSeason);
        Task<AthleteViewModel?> GetByIdAsync(int id);
        Task<Dictionary<EventCategory, List<AthleteViewModel>>> GetActiveAthletesGroupedByEventCategoryAsync(int currentSeason);
        Task<Dictionary<int, List<AthleteViewModel>>> GetFormerAthletesGroupedByGraduationYearAsync(int currentSeason);
        Task<int> CreateAsync(AthleteViewModel athlete);
        Task<bool> UpdateAsync(AthleteViewModel athlete);
        Task<bool> DeleteAsync(int id);
        Task<AthleteDetailsViewModel?> GetAthleteDetailsAsync(string slug, int currentSeason);
    }
}
