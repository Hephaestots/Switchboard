using Switchboard.Abstractions;

namespace Switchboard.Publishers;

/// <summary>Starts every handler, then waits for all of them (<c>Task.WhenAll</c>). Concurrent, not parallel: see <see cref="Options.SwitchboardOptions.PublishConcurrently"/>.</summary>
internal sealed class TaskWhenAllPublisher : INotificationPublisher
{
    public async ValueTask PublishAsync<TNotification>(
        IReadOnlyList<INotificationHandler<TNotification>> handlers,
        TNotification notification,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        // Cancellation wins, as in the sequential publishers: a publish whose token is already cancelled throws,
        // even with zero handlers, and calls no handler, so one that ignores the token can't do its side effect anyway.
        cancellationToken.ThrowIfCancellationRequested();

        // If the count is zero, there's nothing to await, return.
        if (handlers.Count == 0)
            return;

        var tasks = new Task<Exception?>[handlers.Count];
        var started = 0;

        // Handlers start one after another on this thread, so one can cancel the token (synchronously, before its
        // first await) while others are still unstarted. Check before each start, as the sequential publishers do
        // between handlers. We can't throw from here: the handlers already started must still be awaited, or their
        // failures would go unobserved.
        for (; started < handlers.Count; started++)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            tasks[started] = InvokeAsync(handlers[started], notification, cancellationToken);
        }

        // Only the cancellation path copies: the unstarted slots are null and can't be awaited.
        var outcomes = await Task.WhenAll(started == tasks.Length ? tasks : tasks[..started]).ConfigureAwait(false);

        List<Exception>? exceptions = null;
        OperationCanceledException? canceledException = null;

        foreach (var outcome in outcomes)
        {
            if (outcome is null)
                continue;

            if (PublishOutcome.IsCancellation(outcome, cancellationToken, out var canceled))
            {
                canceledException ??= canceled;
                continue;
            }

            (exceptions ??= []).Add(outcome);
        }

        // Handlers were skipped because of the cancellation, so the publish was cancelled even if no started handler
        // noticed (one can cancel the token and return normally). Failures still win, in ThrowIfAny.
        if (started < handlers.Count)
            canceledException ??= new OperationCanceledException(cancellationToken);

        PublishOutcome.ThrowIfAny(exceptions, canceledException);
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
