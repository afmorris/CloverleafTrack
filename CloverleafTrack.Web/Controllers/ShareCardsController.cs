using CloverleafTrack.Web.ShareCards;
using Microsoft.AspNetCore.Mvc;

namespace CloverleafTrack.Web.Controllers;

/// <summary>Generic share cards for the home and index pages; per-page cards live next to their page's action (issue #46).</summary>
public class ShareCardsController : Controller
{
    [HttpGet("/cards/{section}.png")]
    public IActionResult Section(string section)
    {
        var card = ShareCardFactory.ForSection(section);
        return card == null ? NotFound() : File(card.ToPng(), "image/png");
    }
}
