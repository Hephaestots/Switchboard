using Switchboard.Abstractions;

namespace Switchboard.Wrappers;

/// <summary>
/// The handlers registered under one <c>INotificationHandler&lt;X&gt;</c> service type, where <c>X</c> is
/// <typeparamref name="TNotification"/> or one of its notification base types. Built once per pair by
/// <see cref="NotificationHandlerWrapperCache"/>, so resolving needs no reflection.
/// </summary>
internal abstract class NotificationHandlerGroup<TNotification>
    where TNotification : INotification
{
    /// <summary>Resolves the group's handlers and appends them, in registration order, to <paramref name="handlers"/>.</summary>
    public abstract void Resolve(IServiceProvider serviceProvider, List<INotificationHandler<TNotification>> handlers);
}
