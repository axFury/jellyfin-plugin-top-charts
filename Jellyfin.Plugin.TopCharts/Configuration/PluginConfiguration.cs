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
    /// Whether weekly chart refresh is enabled.
    /// </summary>
    public bool AutomaticRefreshEnabled { get; set; } = true;

    /// <summary>
    /// Optional Seerr base URL. Integration is not active in v0.1.0.
    /// </summary>
    public string SeerrUrl { get; set; } = string.Empty;
}
