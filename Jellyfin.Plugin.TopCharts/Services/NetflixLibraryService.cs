using System.Globalization;
using System.Text;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.TopCharts.Models;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;

namespace Jellyfin.Plugin.TopCharts.Services;

/// <summary>
/// Matches Netflix weekly chart titles to movies and series visible to a Jellyfin user.
/// </summary>
public sealed class NetflixLibraryService(ILibraryManager libraryManager, NetflixChartsService chartsService, SeerrClient seerrClient)
{
    /// <summary>
    /// Gets the latest Netflix chart enriched with matching Jellyfin library items.
    /// </summary>
    public async Task<NetflixLibraryChartsResponse> GetLibraryChartsAsync(
        string countryCode,
        int cacheDurationHours,
        Func<BaseItem, bool> isVisible,
        string? seerrUrl = null,
        string? seerrApiKey = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(isVisible);
        var charts = await chartsService.GetLatestAsync(countryCode, cacheDurationHours, cancellationToken: cancellationToken).ConfigureAwait(false);

        var movies = libraryManager.GetItemList(new InternalItemsQuery
        {
            Recursive = true,
            IncludeItemTypes = [BaseItemKind.Movie]
        }).OfType<Movie>().Where(isVisible).ToArray();

        var series = libraryManager.GetItemList(new InternalItemsQuery
        {
            Recursive = true,
            IncludeItemTypes = [BaseItemKind.Series]
        }).OfType<Series>().Where(isVisible).ToArray();

        var movieIndex = BuildIndex(movies);
        var seriesIndex = BuildIndex(series);
        var movieEntries = new List<NetflixLibraryEntry>();
        var seriesEntries = new List<NetflixLibraryEntry>();

        foreach (var chart in charts.OrderBy(x => x.Rank))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var isMovie = chart.Category.StartsWith("Films", StringComparison.OrdinalIgnoreCase);
            var isTv = chart.Category.StartsWith("TV", StringComparison.OrdinalIgnoreCase);
            if (!isMovie && !isTv)
            {
                continue;
            }

            var match = FindMatch(isMovie ? movieIndex : seriesIndex, chart.Title);
            var posterUrl = match is null
                && !string.IsNullOrWhiteSpace(seerrUrl)
                && !string.IsNullOrWhiteSpace(seerrApiKey)
                    ? await seerrClient.GetPosterUrlAsync(
                        seerrUrl,
                        seerrApiKey,
                        chart.Title,
                        isMovie ? "movie" : "tv",
                        cancellationToken).ConfigureAwait(false)
                    : null;

            var entry = new NetflixLibraryEntry(
                chart,
                match is not null,
                match?.Id,
                match?.Name,
                match?.ProductionYear,
                match is null ? posterUrl : $"/Items/{match.Id:D}/Images/Primary?maxWidth=342");

            (isMovie ? movieEntries : seriesEntries).Add(entry);
        }

        var week = charts.Count > 0 ? charts.Max(x => x.Week) : DateOnly.MinValue;
        return new NetflixLibraryChartsResponse(
            countryCode.Trim().ToUpperInvariant(),
            week,
            movieEntries.OrderBy(x => x.Chart.Rank).ToArray(),
            seriesEntries.OrderBy(x => x.Chart.Rank).ToArray());
    }

    private static Dictionary<string, BaseItem> BuildIndex(IEnumerable<BaseItem> items)
    {
        var index = new Dictionary<string, BaseItem>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            AddName(index, item.Name, item);
            AddName(index, item.OriginalTitle, item);
        }

        return index;
    }

    private static void AddName(IDictionary<string, BaseItem> index, string? name, BaseItem item)
    {
        var normalized = NormalizeTitle(name);
        if (normalized.Length > 0)
        {
            index.TryAdd(normalized, item);
        }
    }

    private static BaseItem? FindMatch(IReadOnlyDictionary<string, BaseItem> index, string title)
    {
        var normalized = NormalizeTitle(title);
        return normalized.Length > 0 && index.TryGetValue(normalized, out var item) ? item : null;
    }

    private static string NormalizeTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return string.Empty;
        }

        var decomposed = title.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
