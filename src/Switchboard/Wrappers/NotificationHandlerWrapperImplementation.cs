using Microsoft.Extensions.DependencyInjection;

using Switchboard.Abstractions;
using Switchboard.Publishers;

namespace Switchboard.Wrappers;

internal sealed class NotificationHandlerWrapperImplementation<TNotification> : NotificationHandlerWrapper
    where TNotification : INotification
{
    /// <summary>
    /// Resolves the handlers for <typeparamref name="TNotification"/> and the registered <see cref="INotificationPublisher"/>
    /// (<see cref="ForeachAwaitAllPublisher"/> if none is registered), casts the notification once, and lets the publisher invoke them.
    /// </summary>
    public override ValueTask DispatchAsync(
        INotification notification,
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken)
    {
        var publisher = serviceProvider.GetService<INotificationPublisher>()
            ?? ForeachAwaitAllPublisher.Instance;

        return publisher.PublishAsync(
            serviceProvider.GetServices<INotificationHandler<TNotification>>(),
            (TNotification)notification,
            cancellationToken);
    }
}
