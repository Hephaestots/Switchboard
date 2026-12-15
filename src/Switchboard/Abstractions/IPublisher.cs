namespace Switchboard.Abstractions;

/// <summary>
/// Publishes notifications to all registered handlers.
/// </summary>
public interface IPublisher
{
    ValueTask PublishAsync(INotification notification, CancellationToken cancellationToken = default);
}
