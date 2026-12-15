using System.Runtime.ExceptionServices;

using Switchboard.Abstractions;

namespace Switchboard.Publishers;

/// <summary>Awaits handlers one at a time in registration order; failures are collected and the remaining handlers still run. The default.</summary>
internal sealed class ForeachAwaitAllPublisher : INotificationPublisher
{
    public static readonly ForeachAwaitAllPublisher Instance = new();

    public async ValueTask PublishAsync<TNotification>(
        IEnumerable<INotificationHandler<TNotification>> handlers, 
        TNotification notification, 
        CancellationToken cancellationToken) 
        where TNotification : INotification
    {
        // Cancellation wins: a publish whose token is already cancelled throws, even with zero handlers.
        // (The check inside the loop then handles cancellation between handlers.)
        cancellationToken.ThrowIfCancellationRequested();

        List<Exception>? exceptions = null;
        OperationCanceledException? cancellation = null;

        foreach (var handler in handlers)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                await handler.HandleAsync(notification, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
            {
                // Every remaining handler would only hit ThrowIfCancellationRequested.
                cancellation = ex;
                break;
            }
            catch (Exception ex)
            {
                (exceptions ??= []).Add(ex);
            }
        }

        if (exceptions is not null)
            throw new AggregateException(exceptions);

        if (cancellation is not null)
            ExceptionDispatchInfo.Throw(cancellation);
    }
}
