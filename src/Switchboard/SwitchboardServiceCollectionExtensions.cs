using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Switchboard.Options;

namespace Switchboard;

/// <remarks>
/// Provisional: written during step 2 only to choose a notification publisher. Step 4 owns DI registration and may
/// reshape or replace it.
/// </remarks>
public static class SwitchboardServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the notification publisher chosen in <paramref name="configure"/>, replacing any earlier one.
        /// Without a choice it registers nothing: the mediator then uses its default (every handler runs, in order),
        /// which is defined in one place only, the mediator's fallback.
        /// </summary>
        public IServiceCollection AddSwitchboard(Action<SwitchboardOptions>? configure = null)
        {
            var options = new SwitchboardOptions();

            configure?.Invoke(options);

            if (options.NotificationPublisher is { } chosen)
                services.Replace(chosen);

            return services;
        }
    }
}
