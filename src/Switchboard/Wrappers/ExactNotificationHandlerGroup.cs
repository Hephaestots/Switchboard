using Microsoft.Extensions.DependencyInjection;

using Switchboard.Abstractions;

namespace Switchboard.Wrappers;

/// <summary>
/// Handlers registered under <c>INotificationHandler&lt;TNotification&gt;</c> itself: they're already called through
/// the interface they were registered under, so they need no adapter.
/// </summary>
internal sealed class ExactNotificationHandlerGroup<TNotification> : NotificationHandlerGroup<TNotification>
    where TNotification : INotification
{
    public override void Resolve(IServiceProvider serviceProvider, List<INotificationHandler<TNotification>> handlers) =>
        handlers.AddRange(serviceProvider.GetServices<INotificationHandler<TNotification>>());
}
