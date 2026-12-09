namespace Jellyfin.Plugin.TopCharts.Models;

/// <summary>
/// A Netflix chart entry enriched with its matching Jellyfin library item, when available.
/// </summary>
public sealed record NetflixLibraryEntry(
    NetflixChartEntry Chart,
    bool Available,
    Guid? ItemId,
    string? ItemName,
    int? ProductionYear,
    string? PosterUrl);

/// <summary>
/// Netflix chart entries split into movie and TV sections for client rendering.
/// </summary>
public sealed record NetflixLibraryChartsResponse(
    string CountryCode,
    DateOnly Week,
    IReadOnlyList<NetflixLibraryEntry> Movies,
    IReadOnlyList<NetflixLibraryEntry> Series);
