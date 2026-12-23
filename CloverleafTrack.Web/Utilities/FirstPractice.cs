using System.Globalization;

namespace CloverleafTrack.Web.Utilities;

public static class FirstPractice
{
    /// <summary>Season:FirstPractice in appsettings.json. The pages don't mention a date that has passed, or none at all.</summary>
    public static DateTime? Read(IConfiguration configuration) =>
        DateTime.TryParseExact(configuration["Season:FirstPractice"], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
}
