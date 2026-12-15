using Switchboard.Abstractions;

namespace Switchboard.Publishers;

/// <summary>Awaits handlers one at a time in registration order and stops at the first failure.</summary>
internal sealed class ForeachAwaitPublisher : INotificationPublisher
{
    public async ValueTask PublishAsync<TNotification>(
        IEnumerable<INotificationHandler<TNotification>> handlers,
        TNotification notification,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        foreach (var handler in handlers)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await handler.HandleAsync(notification, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                throw new AggregateException(ex);
            }
        }
    }
}
