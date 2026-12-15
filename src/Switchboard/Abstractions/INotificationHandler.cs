namespace Switchboard.Abstractions;

/// <summary>
/// Handles notifications asynchronously.
/// </summary>
/// <remarks>
/// <c>ValueTask</c> lets a handler that finishes synchronously return <c>ValueTask.CompletedTask</c> without allocating.
/// The publisher consumes each returned <c>ValueTask</c> exactly once: it awaits it directly, or, when it needs a
/// <c>Task</c> (e.g. for <c>Task.WhenAll</c>), converts it once with <c>AsTask()</c> and only uses the <c>Task</c> from then on.
/// </remarks>
public interface INotificationHandler<in TNotification> 
    where TNotification : INotification
{
    ValueTask HandleAsync(TNotification notification, CancellationToken cancellationToken);
}
