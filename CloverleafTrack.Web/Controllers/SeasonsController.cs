using CloverleafTrack.Services;
using CloverleafTrack.Services.Interfaces;
using CloverleafTrack.Web.Pdf;
using CloverleafTrack.Web.ShareCards;
using CloverleafTrack.Web.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace CloverleafTrack.Web.Controllers;

public class SeasonsController(ISeasonService seasonService, IScoringService scoringService, ISeasonWrapService wrapService, IMeetService meetService, ISeoUrlBuilder seoUrls, IConfiguration configuration) : Controller
{
    public async Task<IActionResult> Index()
    {
        return View(SeasonsPageBuilder.Build(await meetService.GetMeetsIndexAsync(), FirstPractice.Read(configuration), DateTime.Today));
    }

    [HttpGet("/seasons/{name}/scoring")]
    public async Task<IActionResult> Scoring(string name)
    {
        var season = await seasonService.GetSeasonAsync(name);
        if (season == null)
        {
            return NotFound();
        }

        if (!season.ScoringEnabled)
        {
            return NotFound();
        }

        var vm = await scoringService.GetSeasonScoringAsync(season.Id);
        if (vm == null)
        {
            return NotFound();
        }

        return View(vm);
    }

    /// <summary>Social share card (og:image) for the season page and season wrap (issue #46).</summary>
    [HttpGet("/seasons/{name}/card.png")]
    public async Task<IActionResult> Card(string name)
    {
        var vm = await wrapService.GetSeasonWrapAsync(name);
        if (vm == null)
        {
            return NotFound();
        }

        return File(ShareCardFactory.ForSeason(vm).ToPng(), "image/png");
    }

    /// <summary>
    /// A season's page, computed live from its data (BRAIN.md [C123]). It has two addresses: /seasons/{name} used to be a page of its
    /// own, and shared links to it must keep working on the static site, which can't redirect. The canonical link is the wrap.
    /// </summary>
    [HttpGet("/seasons/{name}")]
    [HttpGet("/seasons/{name}/wrap")]
    public async Task<IActionResult> Wrap(string name)
    {
        var vm = await wrapService.GetSeasonWrapPageAsync(name, DateTime.Today);
        if (vm == null)
        {
            return NotFound();
        }

        return View(vm);
    }

    /// <summary>The wrap as a one-page poster PDF (linked from the wrap page, so the static export picks it up).</summary>
    [HttpGet("/seasons/{name}/wrap.pdf")]
    public async Task<IActionResult> WrapPdf(string name)
    {
        var vm = await wrapService.GetSeasonWrapAsync(name);
        if (vm == null || !vm.HasData)
        {
            return NotFound();
        }

        return File(SeasonWrapPoster.Generate(vm, seoUrls.BaseUrl), "application/pdf");
    }
}
