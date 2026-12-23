using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using CloverleafTrack.Services.Interfaces;

namespace CloverleafTrack.Web.Controllers;

public class HomeController(IHomeService homeService, IConfiguration configuration) : Controller
{
    public async Task<IActionResult> Index()
    {
        // Season:FirstPractice in appsettings.json. A date that has passed, or none at all, is simply not mentioned.
        DateTime? practice = DateTime.TryParseExact(configuration["Season:FirstPractice"], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
        return View(await homeService.GetHomePageAsync(DateTime.Today, practice));
    }
}
