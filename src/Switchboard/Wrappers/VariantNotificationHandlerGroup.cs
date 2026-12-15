using Microsoft.Extensions.DependencyInjection;

using Switchboard.Abstractions;

namespace Switchboard.Wrappers;

/// <summary>
/// Handlers registered under <c>INotificationHandler&lt;TBase&gt;</c>, a notification base type of
/// <typeparamref name="TNotification"/>. Each one is wrapped so it's called through the interface it was registered under.
/// </summary>
/// <remarks>
/// <para>
/// Variance alone would let these handlers be used as <c>INotificationHandler&lt;TNotification&gt;</c> without a wrapper,
/// but the runtime then picks the implementation for <c>INotificationHandler&lt;TNotification&gt;</c>, not for
/// <c>INotificationHandler&lt;TBase&gt;</c>. A class implementing both runs its exact-type method for its
/// <typeparamref name="TBase"/> registration too, and a class implementing two unrelated variant matches runs whichever
/// interface it declares first. Calling through <c>INotificationHandler&lt;TBase&gt;</c> runs the registered one.
/// </para>
/// <para>
/// Cost: one <see cref="VariantHandler"/> allocation per handler in a base-type group, per publish.
/// </para>
/// </remarks>
internal sealed class VariantNotificationHandlerGroup<TNotification, TBase> : NotificationHandlerGroup<TNotification>
    where TNotification : TBase
    where TBase : INotification
{
    public override void Resolve(IServiceProvider serviceProvider, List<INotificationHandler<TNotification>> handlers)
    {
        foreach (var handler in serviceProvider.GetServices<INotificationHandler<TBase>>())
            handlers.Add(new VariantHandler(handler));
    }

    /// <summary>Calls <paramref name="inner"/> through <c>INotificationHandler&lt;TBase&gt;</c>.</summary>
    private sealed class VariantHandler(INotificationHandler<TBase> inner) : INotificationHandler<TNotification>
    {
        public ValueTask HandleAsync(TNotification notification, CancellationToken cancellationToken) =>
            inner.HandleAsync(notification, cancellationToken);
    }
}
