using Microsoft.Extensions.DependencyInjection;

using Switchboard.Abstractions;
using Switchboard.Publishers;

namespace Switchboard.Wrappers;

/// <param name="groups">
/// One handler group per notification type <typeparamref name="TNotification"/> reaches, most-derived first, built once by
/// <see cref="NotificationHandlerWrapperCache"/>.
/// </param>
internal sealed class NotificationHandlerWrapperImplementation<TNotification>(NotificationHandlerGroup<TNotification>[] groups)
    : NotificationHandlerWrapper
    where TNotification : INotification
{
    private readonly NotificationHandlerGroup<TNotification>[] _groups = groups;

    /// <summary>
    /// Resolves every handler for <typeparamref name="TNotification"/> and its notification base types, and the registered
    /// <see cref="INotificationPublisher"/> (<see cref="ForeachAwaitAllPublisher"/> if none is registered), casts the
    /// notification once, and lets the publisher invoke the handlers.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An already-cancelled token returns a cancelled task before anything is resolved, so no handler is constructed
    /// (resolving runs constructors, which may open connections or create a <c>DbContext</c>). It's returned, not
    /// thrown, so the cancellation reaches the caller the same way a publisher reports it. The publishers keep their
    /// own check: the contract still applies to them, custom ones included.
    /// </para>
    /// <para>
    /// Not async, and the handlers are resolved before the publisher runs: a handler that can't be resolved throws
    /// from this call, before any handler has run, instead of faulting the returned task halfway through.
    /// </para>
    /// </remarks>
    public override ValueTask DispatchAsync(
        INotification notification,
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return ValueTask.FromCanceled(cancellationToken);

        List<INotificationHandler<TNotification>> handlers = [];

        foreach (var group in _groups)
            group.Resolve(serviceProvider, handlers);

        // The only place the default publisher is defined: AddSwitchboard registers a publisher only when one is chosen.
        var publisher = serviceProvider.GetService<INotificationPublisher>()
            ?? ForeachAwaitAllPublisher.Instance;

        return publisher.PublishAsync(handlers, (TNotification)notification, cancellationToken);
    }
}
