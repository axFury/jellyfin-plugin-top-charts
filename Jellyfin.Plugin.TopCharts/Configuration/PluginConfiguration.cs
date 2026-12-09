using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.TopCharts.Configuration;

/// <summary>
/// Persistent settings for Jellyfin Top Charts.
/// </summary>
public sealed class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>
    /// Netflix country code. France is the default.
    /// </summary>
    public string CountryCode { get; set; } = "FR";

    /// <summary>
    /// Number of hours to keep downloaded charts in memory.
    /// </summary>
    public int CacheDurationHours { get; set; } = 6;

    /// <summary>
    /// Optional Seerr base URL configured locally by the server administrator.
    /// </summary>
    public string SeerrUrl { get; set; } = string.Empty;

    /// <summary>
    /// Seerr API key. Stored only in the local Jellyfin plugin configuration.
    /// Never include this value in logs, API responses, source code or release artifacts.
    /// </summary>
    public string SeerrApiKey { get; set; } = string.Empty;
}
