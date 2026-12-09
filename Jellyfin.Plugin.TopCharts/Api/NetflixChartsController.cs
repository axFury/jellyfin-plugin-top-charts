using Jellyfin.Plugin.TopCharts.Models;
using Jellyfin.Plugin.TopCharts.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.TopCharts.Api;

/// <summary>
/// Authenticated endpoints for retrieving Netflix country charts.
/// </summary>
[ApiController]
[Authorize]
[Route("TopCharts")]
public sealed class NetflixChartsController(NetflixChartsService chartsService) : ControllerBase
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
}
