namespace Jellyfin.Plugin.TopCharts.Models;

/// <summary>
/// A single title in an official Netflix country chart.
/// </summary>
public sealed record NetflixChartEntry(
    string CountryCode,
    DateOnly Week,
    string Category,
    int Rank,
    string Title,
    string Season,
    int WeeksInTop10);
