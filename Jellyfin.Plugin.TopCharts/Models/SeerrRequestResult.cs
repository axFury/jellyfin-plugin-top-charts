namespace Jellyfin.Plugin.TopCharts.Models;

/// <summary>
/// Safe result returned after checking or creating a Seerr request.
/// </summary>
public sealed record SeerrRequestResult(
    string Status,
    long? RequestId = null,
    string? Message = null);
