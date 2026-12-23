using System.Text;
using CloverleafTrack.Services;
using CloverleafTrack.Services.Interfaces;
using CloverleafTrack.Web.ShareCards;
using CloverleafTrack.Web.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace CloverleafTrack.Web.Controllers;

public class MeetsController(ILogger<MeetsController> logger, IMeetService meetService, ISeoUrlBuilder seoUrls) : Controller
{
    private readonly ILogger<MeetsController> logger = logger;
    private readonly IMeetService meetService = meetService;

    public async Task<IActionResult> Index()
    {
        var vm = await meetService.GetMeetsIndexAsync();
        return View(MeetsPageBuilder.Build(vm, DateTime.Today));
    }

    /// <summary>
    /// The upcoming meets as a calendar file to import once. A literal route, so it wins over /meets/{slug}. Sent inline, without a
    /// download name: that is what lets an iPhone offer to add every meet instead of saving a file.
    /// </summary>
    [HttpGet("/meets/schedule.ics")]
    public async Task<IActionResult> Schedule()
    {
        var meets = await meetService.GetUpcomingMeetsAsync(DateTime.Today);
        return meets.Count == 0
            ? NotFound()
            : Content(MeetCalendarBuilder.Build(meets, DateTime.UtcNow, m => seoUrls.PageUrl(m.ResultsUrl)), "text/calendar", Encoding.UTF8);
    }

    [HttpGet("/meets/{slug}")]
    public async Task<IActionResult> Details(string slug)
    {
        var vm = await meetService.GetMeetDetailsAsync(slug);
        if (vm == null)
        {
            return NotFound();
        }

        return View(MeetPageBuilder.Build(vm, DateTime.Today));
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