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
        // Cancellation wins: a publish whose token is already cancelled throws, even with zero handlers.
        cancellationToken.ThrowIfCancellationRequested();

        foreach (var handler in handlers)
        {
            // Between handlers: one cancelled mid-publish stops before the next handler starts.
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
