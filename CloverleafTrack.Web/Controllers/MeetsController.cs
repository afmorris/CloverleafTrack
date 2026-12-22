using CloverleafTrack.Services.Interfaces;
using CloverleafTrack.Web.ShareCards;
using Microsoft.AspNetCore.Mvc;

namespace CloverleafTrack.Web.Controllers;

public class MeetsController(ILogger<MeetsController> logger, IMeetService meetService) : Controller
{
    private readonly ILogger<MeetsController> logger = logger;
    private readonly IMeetService meetService = meetService;

    public async Task<IActionResult> Index()
    {
        var vm = await meetService.GetMeetsIndexAsync();
        return View(vm);
    }
    
    [HttpGet("/meets/{slug}")]
    public async Task<IActionResult> Details(string slug)
    {
        var vm = await meetService.GetMeetDetailsAsync(slug);
        if (vm == null)
        {
            return NotFound();
        }

        return View(vm);
    }

    /// <summary>Social share card (og:image) for the meet page (issue #46).</summary>
    [HttpGet("/meets/{slug}/card.png")]
    public async Task<IActionResult> Card(string slug)
    {
        var vm = await meetService.GetMeetDetailsAsync(slug);
        if (vm == null)
        {
            return NotFound();
        }

        return File(ShareCardFactory.ForMeet(vm).ToPng(), "image/png");
    }
}