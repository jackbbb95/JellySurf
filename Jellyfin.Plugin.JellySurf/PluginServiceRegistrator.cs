using Jellyfin.Plugin.JellySurf.Channel;
using Jellyfin.Plugin.JellySurf.Services;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Channels;
using MediaBrowser.Controller.Plugins;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.JellySurf;

/// <summary>
/// Registers JellySurf services, channel provider, and trigger listener into Jellyfin's DI container.
/// </summary>
public class PluginServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddSingleton<StartTimeCalculator>();
        serviceCollection.AddSingleton<JellySurfService>();
        serviceCollection.AddSingleton<TriggerMediaProvider>();
        serviceCollection.AddSingleton<IChannel, JellySurfChannel>();
        serviceCollection.AddHostedService<JellySurfTriggerListener>();
    }
}
