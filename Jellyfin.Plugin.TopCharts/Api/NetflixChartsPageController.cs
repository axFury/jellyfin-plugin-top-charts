using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.TopCharts.Api;

/// <summary>
/// Serves the user-facing Netflix Top 10 page for Jellyfin Web clients.
/// </summary>
[ApiController]
[Authorize]
[Route("TopCharts/Pages")]
public sealed class NetflixChartsPageController : ControllerBase
{
    /// <summary>
    /// Serves the embedded Netflix Top 10 page.
    /// </summary>
    [HttpGet("Netflix")]
    [AllowAnonymous]
    [Produces("text/html")]
    public ActionResult GetNetflixPage()
    {
        const string resourceName = "Jellyfin.Plugin.TopCharts.Pages.netflix.html";
        var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
        return stream is null ? NotFound() : File(stream, "text/html; charset=utf-8");
    }
}
