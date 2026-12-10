using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.TopCharts.Api;

/// <summary>
/// Serves the user-facing Netflix Top 10 page and homepage script for Jellyfin Web clients.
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

    /// <summary>
    /// Serves the homepage integration script for JavaScript Injector.
    /// </summary>
    [HttpGet("Home.js")]
    [AllowAnonymous]
    [Produces("application/javascript")]
    public ActionResult GetHomeScript()
    {
        const string resourceName = "Jellyfin.Plugin.TopCharts.Pages.home.js";
        var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
        return stream is null ? NotFound() : File(stream, "application/javascript; charset=utf-8");
    }
}
