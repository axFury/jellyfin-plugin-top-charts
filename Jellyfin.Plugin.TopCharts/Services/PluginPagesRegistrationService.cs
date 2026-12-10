using System.Reflection;
using System.Runtime.Loader;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.TopCharts.Services;

/// <summary>
/// Registers the Top Charts homepage script with JavaScript Injector and the optional page with Plugin Pages.
/// Both integrations are discovered at runtime to avoid compile-time dependencies.
/// </summary>
public sealed class PluginPagesRegistrationService(ILogger<PluginPagesRegistrationService> logger) : IHostedService
{
    private const string PageId = "jellyfin-top-charts-netflix";
    private const string ScriptId = "a2b1d5e8-6f43-4c79-9e2a-1b7c8d4f6035-homepage";
    private bool _registeredPage;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        RegisterHomepageScript();

        try
        {
            var pluginPagesAssembly = FindPluginAssembly("Jellyfin.Plugin.PluginPages");
            if (pluginPagesAssembly is null)
            {
                logger.LogInformation("Plugin Pages is not installed. The Netflix Top 10 page remains available at /TopCharts/Pages/Netflix.");
                return Task.CompletedTask;
            }

            var pluginInterface = pluginPagesAssembly.GetType("Jellyfin.Plugin.PluginPages.PluginInterface");
            var jObjectType = FindJObjectType();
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
            _registeredPage = true;
            logger.LogInformation("Registered the Netflix Top 10 page in the Jellyfin Web menu.");
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Unable to register the Netflix Top 10 page with Plugin Pages.");
        }

        return Task.CompletedTask;
    }

    private void RegisterHomepageScript()
    {
        try
        {
            var injectorAssembly = FindPluginAssembly("Jellyfin.Plugin.JavaScriptInjector");
            if (injectorAssembly is null)
            {
                logger.LogInformation("JavaScript Injector is not installed. Netflix Top 10 homepage integration was not registered.");
                return;
            }

            var pluginInterface = injectorAssembly.GetType("Jellyfin.Plugin.JavaScriptInjector.PluginInterface");
            var jObjectType = FindJObjectType();
            var parseMethod = jObjectType?.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, [typeof(string)]);
            var registerMethod = pluginInterface?.GetMethod("RegisterScript", BindingFlags.Public | BindingFlags.Static);

            if (parseMethod is null || registerMethod is null)
            {
                logger.LogWarning("JavaScript Injector was found, but its registration API is not compatible.");
                return;
            }

            var version = typeof(Plugin).Assembly.GetName().Version?.ToString(3) ?? "0.6.0";
            var payload = $$"""
                {
                    "id": "{{ScriptId}}",
                    "name": "Netflix Top 10 — AxFlix homepage",
                    "src": "/TopCharts/Pages/Home.js",
                    "module": false,
                    "enabled": true,
                    "requiresAuthentication": true,
                    "pluginId": "{{Plugin.PluginId:D}}",
                    "pluginName": "Jellyfin Top Charts",
                    "pluginVersion": "{{version}}"
                }
                """;

            var script = parseMethod.Invoke(null, [payload]);
            var registered = registerMethod.Invoke(null, [script]);
            if (registered is true)
            {
                logger.LogInformation("Registered the Netflix Top 10 homepage integration with JavaScript Injector.");
            }
            else
            {
                logger.LogWarning("JavaScript Injector did not accept the Netflix Top 10 homepage integration.");
            }
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Unable to register the Netflix Top 10 homepage integration with JavaScript Injector.");
        }
    }

    private static Assembly? FindPluginAssembly(string assemblyName)
        => AssemblyLoadContext.All
            .SelectMany(context => context.Assemblies)
            .FirstOrDefault(assembly => assembly.GetName().Name == assemblyName);

    private static Type? FindJObjectType()
        => AssemblyLoadContext.All
            .SelectMany(context => context.Assemblies)
            .Select(assembly => assembly.GetType("Newtonsoft.Json.Linq.JObject"))
            .FirstOrDefault(type => type is not null);

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        if (!_registeredPage)
        {
            return Task.CompletedTask;
        }

        try
        {
            var pluginPagesAssembly = FindPluginAssembly("Jellyfin.Plugin.PluginPages");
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
