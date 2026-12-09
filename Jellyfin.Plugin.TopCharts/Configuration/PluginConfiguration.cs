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
    /// Optional Seerr base URL. Seerr requests are planned for a later release.
    /// </summary>
    public string SeerrUrl { get; set; } = string.Empty;
}
