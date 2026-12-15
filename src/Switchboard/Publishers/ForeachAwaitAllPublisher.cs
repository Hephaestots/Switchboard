using Switchboard.Abstractions;

namespace Switchboard.Publishers;

/// <summary>Awaits handlers one at a time in registration order; failures are collected and the remaining handlers still run. The default.</summary>
internal sealed class ForeachAwaitAllPublisher : INotificationPublisher
{
    public static readonly ForeachAwaitAllPublisher Instance = new();

    public async ValueTask PublishAsync<TNotification>(
        IReadOnlyList<INotificationHandler<TNotification>> handlers, 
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
            catch (Exception ex)
            {
                if (PublishOutcome.IsCancellation(ex, cancellationToken, out var canceled))
                {
                    cancellation ??= canceled;
                    break;
                }

                (exceptions ??= []).Add(ex);
            }
        }

        PublishOutcome.ThrowIfAny(exceptions, cancellation);
    }
}
