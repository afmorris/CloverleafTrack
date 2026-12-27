using CloverleafTrack.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CloverleafTrack.Areas.Admin.Controllers;

/// <summary>Lists data that is probably wrong. Read-only: every finding links to the page where a person can fix it.</summary>
[Area("Admin")]
public class DataQualityController(IDataQualityService service) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await service.GetReportAsync());

    /// <summary>The same report as JSON, for a script or a Claude Code session.</summary>
    [HttpGet]
    public async Task<IActionResult> List() => Json(await service.GetReportAsync());
}
