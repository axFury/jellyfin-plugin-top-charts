using System.Security.Claims;
using Jellyfin.Plugin.TopCharts.Models;
using Jellyfin.Plugin.TopCharts.Services;
using MediaBrowser.Controller.Library;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.TopCharts.Api;

/// <summary>
/// Authenticated endpoints for retrieving Netflix country charts and library matches.
/// </summary>
[ApiController]
[Authorize]
[Route("TopCharts")]
public sealed class NetflixChartsController(
    NetflixChartsService chartsService,
    NetflixLibraryService libraryService,
    IUserManager userManager) : ControllerBase
{
    /// <summary>
    /// Gets the latest Netflix chart for the configured country, or an optional country override.
    /// </summary>
    [HttpGet("Netflix")]
    [ProducesResponseType(typeof(IReadOnlyList<NetflixChartEntry>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<NetflixChartEntry>>> GetNetflixChart(
        [FromQuery] string? countryCode,
        CancellationToken cancellationToken)
    {
        var configuration = Plugin.Instance?.Configuration;
        var country = string.IsNullOrWhiteSpace(countryCode)
            ? configuration?.CountryCode ?? "FR"
            : countryCode;
        var cacheHours = configuration?.CacheDurationHours ?? 6;

        var entries = await chartsService.GetLatestAsync(
            country,
            cacheHours,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Ok(entries);
    }

    /// <summary>
    /// Forces a fresh download of the configured Netflix country chart.
    /// </summary>
    [HttpPost("Netflix/Refresh")]
    [ProducesResponseType(typeof(IReadOnlyList<NetflixChartEntry>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<NetflixChartEntry>>> RefreshNetflixChart(
        CancellationToken cancellationToken)
    {
        var configuration = Plugin.Instance?.Configuration;
        var country = configuration?.CountryCode ?? "FR";
        var cacheHours = configuration?.CacheDurationHours ?? 6;

        var entries = await chartsService.GetLatestAsync(
            country,
            cacheHours,
            forceRefresh: true,
            cancellationToken).ConfigureAwait(false);

        return Ok(entries);
    }

    /// <summary>
    /// Gets Netflix movie and TV charts enriched with items visible in the authenticated user's library.
    /// </summary>
    [HttpGet("Netflix/Library")]
    [ProducesResponseType(typeof(NetflixLibraryChartsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<NetflixLibraryChartsResponse>> GetNetflixLibraryCharts(
        [FromQuery] string? countryCode,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var user = userManager.GetUserById(userId);
        if (user is null)
        {
            return Unauthorized();
        }

        var configuration = Plugin.Instance?.Configuration;
        var country = string.IsNullOrWhiteSpace(countryCode)
            ? configuration?.CountryCode ?? "FR"
            : countryCode;
        var cacheHours = configuration?.CacheDurationHours ?? 6;

        var response = await libraryService.GetLibraryChartsAsync(
            country,
            cacheHours,
            user,
            cancellationToken).ConfigureAwait(false);

        return Ok(response);
    }
}
