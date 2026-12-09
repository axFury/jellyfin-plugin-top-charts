namespace Jellyfin.Plugin.TopCharts.Models;

/// <summary>
/// A request to send a Netflix chart title to Seerr.
/// </summary>
public sealed record SeerrRequestInput(
    string Title,
    string MediaType,
    int? Year);
