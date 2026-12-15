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
    /// <remarks>
    /// <para>
    /// <b>Which handlers.</b> A notification also reaches the handlers of its notification base types, most-derived first:
    /// handlers for its exact type, then for each base class that implements <see cref="INotification"/>, then for each
    /// interface that derives from <see cref="INotification"/> (an interface before the interfaces it extends; otherwise
    /// deeper interfaces first, then by assembly-qualified name), then <c>INotificationHandler&lt;INotification&gt;</c>
    /// (a catch-all). Within each type, handlers run in registration order. A <c>struct</c> notification has no
    /// notification base classes, but does reach its interfaces' handlers and the catch-all (boxed for those calls).
    /// </para>
    /// <para>
    /// <b>Each registration runs once, as registered.</b> A handler is always called through the interface it was
    /// registered under. A class registered as both <c>INotificationHandler&lt;UserCreated&gt;</c> and
    /// <c>INotificationHandler&lt;INotification&gt;</c> runs its <c>UserCreated</c> method once and its
    /// <see cref="INotification"/> method once. Registrations aren't deduplicated: they give two instances, and comparing
    /// implementation types would hide a deliberate double registration.
    /// </para>
    /// <para>
    /// <b>At least once, not exactly once.</b> Nothing spans the handlers transactionally: a caller retrying a publish
    /// after a failure reruns the handlers that had succeeded, and a crash can land after a handler committed. Handlers
    /// with side effects that mustn't repeat (persistence, payments) need to be idempotent.
    /// </para>
    /// <para>
    /// <b>Resolution.</b> Every handler is resolved before the first one runs, so a handler that can't be resolved
    /// throws from this call itself rather than faulting the returned task.
    /// </para>
    /// </remarks>
    /// <exception cref="AggregateException">
    /// One or more handlers failed, even if only one did.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="cancellationToken"/> was cancelled and no handler failed. A token that's already cancelled
    /// when publishing starts always throws, before any handler runs, even with no handlers registered.
    /// </exception>
    ValueTask PublishAsync(INotification notification, CancellationToken cancellationToken = default);
}
