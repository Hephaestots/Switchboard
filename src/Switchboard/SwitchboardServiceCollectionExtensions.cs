using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Switchboard.Abstractions;
using Switchboard.Options;
using Switchboard.Publishers;

namespace Switchboard;

public static class SwitchboardServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddSwitchboard(Action<SwitchboardOptions>? configure = null)
        {
            var options = new SwitchboardOptions();

            configure?.Invoke(options);

            if (options.NotificationPublisher is { } chosen)
                services.Replace(chosen);
            else
                services.TryAddSingleton<INotificationPublisher, ForeachAwaitAllPublisher>();

            return services;
        }
    }
}
