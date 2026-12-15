namespace Switchboard.Abstractions;

/// <summary>
/// Publishes notifications to all registered handlers.
/// </summary>
public interface IPublisher
{
    /// <summary>
    /// Invokes every handler registered for the notification's runtime type, as the configured
    /// <see cref="INotificationPublisher"/> decides. Zero handlers is not an error.
    /// </summary>
    /// <exception cref="AggregateException">
    /// One or more handlers failed, even if only one did.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="cancellationToken"/> was cancelled and no handler failed.
    /// </exception>
    ValueTask PublishAsync(INotification notification, CancellationToken cancellationToken = default);
}
