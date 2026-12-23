using Microsoft.AspNetCore.Mvc;
using CloverleafTrack.Services.Interfaces;
using CloverleafTrack.Web.Utilities;

namespace CloverleafTrack.Web.Controllers;

public class HomeController(IHomeService homeService, IConfiguration configuration) : Controller
{
    public async Task<IActionResult> Index()
    {
        return View(await homeService.GetHomePageAsync(DateTime.Today, FirstPractice.Read(configuration)));
    }
}
