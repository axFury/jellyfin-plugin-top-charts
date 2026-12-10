using System.Security.Claims;
using Jellyfin.Plugin.TopCharts.Models;
using Jellyfin.Plugin.TopCharts.Services;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Querying;
using MediaBrowser.Controller.Library;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.TopCharts.Api;

/// <summary>
/// Authenticated endpoints for retrieving Netflix country charts, library matches and Seerr requests.
/// </summary>
[ApiController]
[Authorize]
[Route("TopCharts")]
public sealed class NetflixChartsController(
    NetflixChartsService chartsService,
    NetflixLibraryService libraryService,
    SeerrClient seerrClient,
    IUserManager userManager,
    ILibraryManager libraryManager,
    IDtoService dtoService) : ControllerBase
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
        var country = string.IsNullOrWhiteSpace(countryCode) ? configuration?.CountryCode ?? "FR" : countryCode;
        var cacheHours = configuration?.CacheDurationHours ?? 6;
        var entries = await chartsService.GetLatestAsync(country, cacheHours, cancellationToken: cancellationToken).ConfigureAwait(false);
        return Ok(entries);
    }

    /// <summary>
    /// Forces a fresh download of the configured Netflix country chart.
    /// </summary>
    [HttpPost("Netflix/Refresh")]
    [ProducesResponseType(typeof(IReadOnlyList<NetflixChartEntry>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<NetflixChartEntry>>> RefreshNetflixChart(CancellationToken cancellationToken)
    {
        var configuration = Plugin.Instance?.Configuration;
        var country = configuration?.CountryCode ?? "FR";
        var cacheHours = configuration?.CacheDurationHours ?? 6;
        var entries = await chartsService.GetLatestAsync(country, cacheHours, forceRefresh: true, cancellationToken).ConfigureAwait(false);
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
        var country = string.IsNullOrWhiteSpace(countryCode) ? configuration?.CountryCode ?? "FR" : countryCode;
        var cacheHours = configuration?.CacheDurationHours ?? 6;
        var response = await libraryService.GetLibraryChartsAsync(
            country,
            cacheHours,
            item => item.IsVisible(user),
            configuration?.SeerrUrl,
            configuration?.SeerrApiKey,
            cancellationToken).ConfigureAwait(false);
        return Ok(response);
    }

    /// <summary>
    /// Gets available Netflix movie titles as native Jellyfin DTOs for Wholphin CustomEndpoint rows.
    /// </summary>
    [HttpGet("Wholphin/Movies")]
    [ProducesResponseType(typeof(QueryResult<BaseItemDto>), StatusCodes.Status200OK)]
    public Task<ActionResult<QueryResult<BaseItemDto>>> GetWholphinMovies(CancellationToken cancellationToken)
        => GetWholphinItemsAsync(true, cancellationToken);

    /// <summary>
    /// Gets available Netflix TV titles as native Jellyfin DTOs for Wholphin CustomEndpoint rows.
    /// </summary>
    [HttpGet("Wholphin/Series")]
    [ProducesResponseType(typeof(QueryResult<BaseItemDto>), StatusCodes.Status200OK)]
    public Task<ActionResult<QueryResult<BaseItemDto>>> GetWholphinSeries(CancellationToken cancellationToken)
        => GetWholphinItemsAsync(false, cancellationToken);

    private async Task<ActionResult<QueryResult<BaseItemDto>>> GetWholphinItemsAsync(
        bool movies,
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
        var country = configuration?.CountryCode ?? "FR";
        var cacheHours = configuration?.CacheDurationHours ?? 6;
        var charts = await libraryService.GetLibraryChartsAsync(
            country,
            cacheHours,
            item => item.IsVisible(user),
            configuration?.SeerrUrl,
            configuration?.SeerrApiKey,
            cancellationToken).ConfigureAwait(false);

        var entries = movies ? charts.Movies : charts.Series;
        var items = entries
            .Where(entry => entry.Available && entry.ItemId.HasValue)
            .Select(entry => libraryManager.GetItemById<BaseItem>(entry.ItemId!.Value, user))
            .Where(item => item is not null && item.IsVisible(user))
            .Cast<BaseItem>()
            .ToArray();

        var dtos = dtoService.GetBaseItemDtos(items, new DtoOptions(), user, skipVisibilityCheck: true);
        return Ok(new QueryResult<BaseItemDto>(0, dtos.Count, dtos));
    }

    /// <summary>
    /// Requests a chart title through the locally configured Seerr instance.
    /// </summary>
    [HttpPost("Seerr/Request")]
    [ProducesResponseType(typeof(SeerrRequestResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<SeerrRequestResult>> RequestWithSeerr(
        [FromBody] SeerrRequestInput input,
        CancellationToken cancellationToken)
    {
        var configuration = Plugin.Instance?.Configuration;
        if (configuration is null
            || string.IsNullOrWhiteSpace(configuration.SeerrUrl)
            || string.IsNullOrWhiteSpace(configuration.SeerrApiKey))
        {
            return BadRequest(new SeerrRequestResult("not_configured", Message: "Seerr must be configured by the Jellyfin administrator."));
        }

        try
        {
            var result = await seerrClient.RequestAsync(
                configuration.SeerrUrl,
                configuration.SeerrApiKey,
                input,
                cancellationToken).ConfigureAwait(false);

            return result.Status switch
            {
                "invalid_input" => BadRequest(result),
                "not_found" => NotFound(result),
                "ambiguous" => Conflict(result),
                "authentication_failed" or "permission_denied" => StatusCode(StatusCodes.Status502BadGateway, result),
                "invalid_response" => StatusCode(StatusCodes.Status502BadGateway, result),
                _ => Ok(result)
            };
        }
        catch (ArgumentException)
        {
            return BadRequest(new SeerrRequestResult("invalid_configuration", Message: "The Seerr URL configured by the administrator is invalid."));
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new SeerrRequestResult("seerr_unreachable", Message: "Unable to contact the configured Seerr service."));
        }
        catch (System.Text.Json.JsonException)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new SeerrRequestResult("invalid_response", Message: "Seerr returned an unreadable response."));
        }
    }
}
