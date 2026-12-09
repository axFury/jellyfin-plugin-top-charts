using System.Globalization;
using System.Net.Http.Headers;
using Jellyfin.Plugin.TopCharts.Models;

namespace Jellyfin.Plugin.TopCharts.Services;

/// <summary>
/// Downloads and parses Netflix's publicly published weekly country Top 10 dataset.
/// </summary>
public sealed class NetflixChartsClient(HttpClient httpClient)
{
    /// <summary>
    /// URL du fichier officiel des classements Netflix.
    /// </summary>
    public const string DataUrl = "https://www.netflix.com/tudum/top10/data/all-weeks-countries.tsv";

    /// <summary>
    /// Gets the most recent published Films and TV charts for a country.
    /// The country dataset contains weekly ranks, not country-level viewing hours.
    /// </summary>
    public async Task<IReadOnlyList<NetflixChartEntry>> GetLatestAsync(
        string countryCode,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(countryCode);
        var normalizedCountry = countryCode.Trim().ToUpperInvariant();

        using var request = new HttpRequestMessage(HttpMethod.Get, DataUrl);
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("JellyfinTopCharts", "0.1.0"));

        using var response = await httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken).ConfigureAwait(false);

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken)
            .ConfigureAwait(false);
        using var reader = new StreamReader(stream);

        var headerLine = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(headerLine))
        {
            throw new InvalidDataException("Netflix country dataset is empty.");
        }

        var columns = headerLine.Split('\t')
            .Select((name, index) => (Name: NormalizeColumn(name), Index: index))
            .ToDictionary(x => x.Name, x => x.Index, StringComparer.OrdinalIgnoreCase);

        var countryIndex = Required(columns, "country_iso2");
        var weekIndex = Required(columns, "week");
        var categoryIndex = Required(columns, "category");
        var rankIndex = Required(columns, "weekly_rank");
        var titleIndex = Required(columns, "show_title");
        var seasonIndex = Required(columns, "season_title");
        var weeksIndex = Required(columns, "cumulative_weeks_in_top_10");

        DateOnly? latestWeek = null;
        var latestEntries = new List<NetflixChartEntry>();

        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
        {
            if (line.Length == 0)
            {
                continue;
            }

            var fields = line.Split('\t');
            if (fields.Length <= new[] { countryIndex, weekIndex, categoryIndex, rankIndex, titleIndex, seasonIndex, weeksIndex }.Max())
            {
                continue;
            }

            if (!string.Equals(fields[countryIndex], normalizedCountry, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!DateOnly.TryParse(fields[weekIndex], CultureInfo.InvariantCulture, DateTimeStyles.None, out var week))
            {
                continue;
            }

            if (latestWeek is not null && week < latestWeek.Value)
            {
                continue;
            }

            if (latestWeek is null || week > latestWeek.Value)
            {
                latestWeek = week;
                latestEntries.Clear();
            }

            if (!int.TryParse(fields[rankIndex], NumberStyles.Integer, CultureInfo.InvariantCulture, out var rank)
                || rank is < 1 or > 10)
            {
                continue;
            }

            _ = int.TryParse(fields[weeksIndex], NumberStyles.Integer, CultureInfo.InvariantCulture, out var weeksInTop10);

            latestEntries.Add(new NetflixChartEntry(
                normalizedCountry,
                week,
                fields[categoryIndex],
                rank,
                fields[titleIndex],
                fields[seasonIndex],
                weeksInTop10));
        }

        return latestEntries
            .OrderBy(x => x.Category, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Rank)
            .ToArray();
    }

    private static int Required(IReadOnlyDictionary<string, int> columns, string name)
    {
        if (!columns.TryGetValue(name, out var index))
        {
            throw new InvalidDataException($"Netflix dataset is missing the required '{name}' column.");
        }

        return index;
    }

    private static string NormalizeColumn(string name)
        => name.Trim().TrimStart('\uFEFF').ToLowerInvariant();
}
