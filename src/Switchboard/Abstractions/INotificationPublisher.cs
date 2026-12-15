namespace Switchboard.Abstractions;

/// <summary>
/// Decides how the handlers of one notification are invoked: in which order, concurrently or not,
/// and what happens when one fails.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="IPublisher.PublishAsync"/> promises its callers the contract below, and passes on whatever the
/// publisher does. The compiler can't enforce it, so every implementation, custom ones included, has to follow it:
/// </para>
/// <list type="bullet">
/// <item><description>
/// Zero handlers is not an error: complete successfully (unless the token is already cancelled, see below).
/// </description></item>
/// <item><description>
/// Report outcomes through the returned <see cref="ValueTask"/>, never by throwing from the call itself
/// (an <c>async</c> method does this for you). Call each handler at most once and consume each
/// <see cref="ValueTask"/> it returns exactly once.
/// </description></item>
/// <item><description>
/// Handler failures surface as an <see cref="AggregateException"/>, even when only one handler failed, so the
/// exception's type doesn't depend on how many handlers failed. A handler that publishes a failing notification
/// itself nests one aggregate in another; callers use <see cref="AggregateException.Flatten"/> to reach the originals.
/// </description></item>
/// <item><description>
/// Cancellation wins: if <c>cancellationToken</c> is already cancelled when publishing starts, throw before calling
/// any handler, even when there are none. Check again before each further handler starts, whether handlers run one
/// after another or are started together in a loop: a handler that cancels the token keeps the rest from starting.
/// Handlers already started are still awaited, and skipping any because of cancellation means the publish was cancelled.
/// </description></item>
/// <item><description>
/// When <c>cancellationToken</c> is cancelled and no handler failed, throw the
/// <see cref="OperationCanceledException"/> itself, unwrapped. An <see cref="OperationCanceledException"/> from a
/// handler while <c>cancellationToken</c> is <em>not</em> cancelled (e.g. the handler's own timeout) is a failure.
/// </description></item>
/// <item><description>
/// All handlers come from the caller's DI scope, so they share its scoped services.
/// </description></item>
/// </list>
/// </remarks>
public interface INotificationPublisher
{
    ValueTask PublishAsync<TNotification>(
        IReadOnlyList<INotificationHandler<TNotification>> handlers,
        TNotification notification,
        CancellationToken cancellationToken)
        where TNotification : INotification;
}
