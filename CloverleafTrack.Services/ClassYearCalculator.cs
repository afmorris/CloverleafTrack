using CloverleafTrack.Models;

namespace CloverleafTrack.Services;

/// <summary>
/// Single source of truth for "what class was this athlete in when this performance happened."
/// Extracted from LeaderboardService (originally private) so AthleteService's career chart
/// (issue #26) can reuse the exact same August school-year rule instead of reimplementing it.
/// </summary>
public static class ClassYearCalculator
{
    /// <summary>
    /// Returns the athlete's class (Freshman/Sophomore/Junior/Senior) at the time the performance
    /// was set, based on the athlete's graduation year and the meet date. Returns null for relays
    /// or unknown graduation years. School year boundary: August or later means the school year
    /// that ends in meetDate.Year + 1.
    /// </summary>
    public static string? GetClassAtTimeOfPerformance(int? graduationYear, DateTime meetDate)
    {
        if (!graduationYear.HasValue) return null;
        return (graduationYear.Value - SchoolYear(meetDate)) switch
        {
            0 => "Senior",
            1 => "Junior",
            2 => "Sophomore",
            3 => "Freshman",
            _ => null
        };
    }

    /// <summary>The year a school year ends in, which is the year its seniors graduate. August or later belongs to the next one.</summary>
    public static int SchoolYear(DateTime date) => date.Month >= 8 ? date.Year + 1 : date.Year;

    /// <summary>
    /// The year this team's seniors graduate: the school year we are in, or the current season's if that was set up early. Every
    /// page uses this for grades and "on the team", because the next season is usually added months after the last one ends.
    /// </summary>
    public static int TeamYear(Season? currentSeason, DateTime today) => Math.Max(currentSeason?.EndDate.Year ?? 0, SchoolYear(today));

    /// <summary>
    /// The school year that ends in <paramref name="graduationYear"/>: August 1 of the previous year up to (not including)
    /// August 1 of the graduation year. Same boundary as <see cref="GetClassAtTimeOfPerformance"/>, so a class's senior
    /// season is exactly the meets for which that method returns "Senior".
    /// </summary>
    public static (DateTime StartInclusive, DateTime EndExclusive) GetSeniorSchoolYear(int graduationYear) =>
        (new DateTime(graduationYear - 1, 8, 1), new DateTime(graduationYear, 8, 1));
}
