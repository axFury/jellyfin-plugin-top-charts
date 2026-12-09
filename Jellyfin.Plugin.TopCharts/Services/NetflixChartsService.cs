using Jellyfin.Plugin.TopCharts.Models;

namespace Jellyfin.Plugin.TopCharts.Services;

/// <summary>
/// Provides an in-memory cache for the latest Netflix country charts.
/// </summary>
public sealed class NetflixChartsService(NetflixChartsClient client)
{
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private IReadOnlyList<NetflixChartEntry> _entries = Array.Empty<NetflixChartEntry>();
    private string? _cachedCountry;
    private DateTimeOffset _expiresAt = DateTimeOffset.MinValue;

    /// <summary>
    /// Gets the latest chart, downloading it when the cache is empty or expired.
    /// </summary>
    public async Task<IReadOnlyList<NetflixChartEntry>> GetLatestAsync(
        string countryCode,
        int cacheDurationHours,
        bool forceRefresh = false,
        CancellationToken cancellationToken = default)
    {
        var country = countryCode.Trim().ToUpperInvariant();
        if (country.Length != 2 || country.Any(c => !char.IsAsciiLetter(c)))
        {
            throw new ArgumentException("Country code must contain two ASCII letters.", nameof(countryCode));
        }

        await _refreshLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!forceRefresh
                && string.Equals(_cachedCountry, country, StringComparison.Ordinal)
                && _entries.Count > 0
                && DateTimeOffset.UtcNow < _expiresAt)
            {
                return _entries;
            }

            var latest = await client.GetLatestAsync(country, cancellationToken).ConfigureAwait(false);
            _entries = latest;
            _cachedCountry = country;
            _expiresAt = DateTimeOffset.UtcNow.AddHours(Math.Clamp(cacheDurationHours, 1, 72));
            return _entries;
        }
        finally
        {
            _refreshLock.Release();
        }
    }
}
