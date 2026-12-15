using Switchboard.Abstractions;

namespace Switchboard.Wrappers;

internal abstract class NotificationHandlerWrapper
{
    public abstract ValueTask DispatchAsync(
        INotification notification,
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken);
}
