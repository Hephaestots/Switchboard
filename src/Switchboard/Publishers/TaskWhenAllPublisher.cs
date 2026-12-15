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

        var outcomes = await Task.WhenAll(
            handlers.Select(handler => InvokeAsync(handler, notification, cancellationToken))).ConfigureAwait(false);

        var errors = outcomes
            .OfType<Exception>()
            .Where(ex => ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            .ToArray();

        if (errors.Length > 0)
            throw new AggregateException(errors);

        if (outcomes.OfType<OperationCanceledException>().FirstOrDefault() is { } cancellation)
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
