using Microsoft.AspNetCore.Mvc;
using CloverleafTrack.Services;
using CloverleafTrack.Services.Interfaces;
using CloverleafTrack.Web.Pdf;
using CloverleafTrack.Web.ShareCards;
using CloverleafTrack.Web.Utilities;

namespace CloverleafTrack.Web.Controllers;

public class RosterController(IAthleteService athleteService, ISeasonService seasonService, IAthleteWrapService wrapService, ISeoUrlBuilder seoUrls) : Controller
{
    public async Task<IActionResult> Index()
    {
        var currentSeason = await seasonService.GetCurrentSeasonAsync();
        var active = await athleteService.GetActiveAthletesGroupedByEventCategoryAsync(currentSeason);
        var former = await athleteService.GetFormerAthletesGroupedByGraduationYearAsync(currentSeason);
        return View(RosterBuilder.Build(active, former));
    }

    /// <summary>Everyone no longer on the team. A literal route, so it wins over /roster/{slug}.</summary>
    [HttpGet("/roster/former")]
    public async Task<IActionResult> Former()
    {
        var currentSeason = await seasonService.GetCurrentSeasonAsync();
        return View(RosterBuilder.BuildFormer(await athleteService.GetFormerAthletesGroupedByGraduationYearAsync(currentSeason), currentSeason));
    }

    [HttpGet("/roster/{slug}")]
    public async Task<IActionResult> Details(string slug)
    {
        var currentSeason = await seasonService.GetCurrentSeasonAsync();
        var vm = await athleteService.GetAthleteDetailsAsync(slug, currentSeason);

        if (vm == null)
        {
            return NotFound();
        }

        return View(AthletePageBuilder.Build(vm));
    }

    /// <summary>Social share card (og:image) for the athlete page and career wrap (issue #46).</summary>
    [HttpGet("/roster/{slug}/card.png")]
    public async Task<IActionResult> Card(string slug)
    {
        var currentSeason = await seasonService.GetCurrentSeasonAsync();
        var vm = await athleteService.GetAthleteDetailsAsync(slug, currentSeason);
        if (vm == null)
        {
            return NotFound();
        }

        return File(ShareCardFactory.ForAthlete(vm).ToPng(), "image/png");
    }

    /// <summary>Athlete career wrap: highlights, biggest improvements, season by season (BRAIN.md [C126]).</summary>
    [HttpGet("/roster/{slug}/wrap")]
    public async Task<IActionResult> Wrap(string slug)
    {
        var vm = await wrapService.GetAthleteWrapPageAsync(slug);
        if (vm == null)
        {
            return NotFound();
        }

        return View(vm);
    }

    /// <summary>The wrap as a one-page poster PDF (linked from the wrap page, so the static export picks it up).</summary>
    [HttpGet("/roster/{slug}/wrap.pdf")]
    public async Task<IActionResult> WrapPdf(string slug)
    {
        var vm = await wrapService.GetAthleteWrapAsync(slug);
        if (vm == null || !vm.HasData)
        {
            return NotFound();
        }

        return File(AthleteWrapPoster.Generate(vm, seoUrls.BaseUrl), "application/pdf");
    }
}
