using System.Reflection;
using System.Runtime.Loader;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.TopCharts.Services;

/// <summary>
/// Optionally registers the user-facing Top Charts page with the Plugin Pages companion plugin.
/// No compile-time dependency on Plugin Pages is required.
/// </summary>
public sealed class PluginPagesRegistrationService(ILogger<PluginPagesRegistrationService> logger) : IHostedService
{
    private const string PageId = "jellyfin-top-charts-netflix";
    private bool _registered;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            var pluginPagesAssembly = AssemblyLoadContext.All
                .SelectMany(context => context.Assemblies)
                .FirstOrDefault(assembly => assembly.GetName().Name == "Jellyfin.Plugin.PluginPages");

            if (pluginPagesAssembly is null)
            {
                logger.LogInformation("Plugin Pages is not installed. The Netflix Top 10 page remains available at /TopCharts/Pages/Netflix.");
                return Task.CompletedTask;
            }

            var pluginInterface = pluginPagesAssembly.GetType("Jellyfin.Plugin.PluginPages.PluginInterface");
            var jsonAssembly = AssemblyLoadContext.All
                .SelectMany(context => context.Assemblies)
                .FirstOrDefault(assembly => assembly.GetType("Newtonsoft.Json.Linq.JObject") is not null);
            var jObjectType = jsonAssembly?.GetType("Newtonsoft.Json.Linq.JObject");
            var parseMethod = jObjectType?.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, [typeof(string)]);
            var registerMethod = pluginInterface?.GetMethod("RegisterPage", BindingFlags.Public | BindingFlags.Static);

            if (parseMethod is null || registerMethod is null)
            {
                logger.LogWarning("Plugin Pages was found, but its registration API is not compatible. The page can still be opened directly at /TopCharts/Pages/Netflix.");
                return Task.CompletedTask;
            }

            const string payload = """
                {
                    "id": "jellyfin-top-charts-netflix",
                    "url": "/TopCharts/Pages/Netflix",
                    "displayText": "Netflix Top 10",
                    "icon": "leaderboard"
                }
                """;

            var page = parseMethod.Invoke(null, [payload]);
            registerMethod.Invoke(null, [page]);
            _registered = true;
            logger.LogInformation("Registered the Netflix Top 10 page in the Jellyfin Web menu.");
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Unable to register the Netflix Top 10 page with Plugin Pages.");
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        if (!_registered)
        {
            return Task.CompletedTask;
        }

        try
        {
            var pluginPagesAssembly = AssemblyLoadContext.All
                .SelectMany(context => context.Assemblies)
                .FirstOrDefault(assembly => assembly.GetName().Name == "Jellyfin.Plugin.PluginPages");
            var removeMethod = pluginPagesAssembly?
                .GetType("Jellyfin.Plugin.PluginPages.PluginInterface")?
                .GetMethod("RemovePage", BindingFlags.Public | BindingFlags.Static);

            removeMethod?.Invoke(null, [PageId]);
        }
        catch (Exception exception)
        {
            logger.LogDebug(exception, "Unable to unregister the Netflix Top 10 page from Plugin Pages.");
        }

        return Task.CompletedTask;
    }
}
