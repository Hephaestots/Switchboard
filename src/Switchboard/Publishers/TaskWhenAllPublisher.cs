using System.Runtime.ExceptionServices;

using Switchboard.Abstractions;

namespace Switchboard.Publishers;

/// <summary>Starts every handler, then waits for all of them (<c>Task.WhenAll</c>). Concurrent, not parallel: see <see cref="Options.SwitchboardOptions.PublishConcurrently"/>.</summary>
internal sealed class TaskWhenAllPublisher : INotificationPublisher
{
    public async ValueTask PublishAsync<TNotification>(
        IEnumerable<INotificationHandler<TNotification>> handlers,
        TNotification notification,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        // Cancellation wins, as in the sequential publishers: a publish whose token is already cancelled throws,
        // even with zero handlers, and calls no handler, so one that ignores the token can't do its side effect anyway.
        cancellationToken.ThrowIfCancellationRequested();

        // If the handlers can't be counted without enumerating, materializing them to determine the true count is necessary.
        if (!handlers.TryGetNonEnumeratedCount(out var count))
        {
            var handlerArray = handlers.ToArray();
            handlers = handlerArray;
            count = handlerArray.Length;
        }

        // If the count is zero, there's nothing to await, return.
        if (count == 0)
            return;

        var tasks = new Task<Exception?>[count];
        var i = 0;

        foreach (var handler in handlers)
            tasks[i++] = InvokeAsync(handler, notification, cancellationToken);

        var outcomes = await Task.WhenAll(tasks).ConfigureAwait(false);

        List<Exception>? exceptions = null;
        OperationCanceledException? canceledException = null;

        foreach (var outcome in outcomes)
        {
            if (outcome is null)
                continue;

            if (outcome is OperationCanceledException canceled && cancellationToken.IsCancellationRequested)
            {
                canceledException ??= canceled;
                continue;
            }

            (exceptions ??= []).Add(outcome);
        }

        if (exceptions is not null)
            throw new AggregateException(exceptions);

        if (canceledException is { } cancellation)
            ExceptionDispatchInfo.Throw(cancellation);
    }

    private static async Task<Exception?> InvokeAsync<TNotification>(
        INotificationHandler<TNotification> handler,
        TNotification notification,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        try
        {
            await handler.HandleAsync(notification, cancellationToken).ConfigureAwait(false);
            return null;
        }
        catch (Exception ex) { return ex; }
    }
}
