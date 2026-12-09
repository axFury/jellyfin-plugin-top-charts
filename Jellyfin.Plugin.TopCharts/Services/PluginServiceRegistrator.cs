using Jellyfin.Plugin.TopCharts.Services;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Jellyfin.Plugin.TopCharts;

/// <summary>
/// Registers plugin services in Jellyfin's dependency injection container.
/// </summary>
public sealed class PluginServiceRegistrator : IPluginServiceRegistrator
{
    /// <inheritdoc />
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddHttpClient<NetflixChartsClient>();
        serviceCollection.AddHttpClient<SeerrClient>();
        serviceCollection.AddSingleton<NetflixChartsService>();
        serviceCollection.AddSingleton<NetflixLibraryService>();
        serviceCollection.AddSingleton<IHostedService, PluginPagesRegistrationService>();
    }
}
