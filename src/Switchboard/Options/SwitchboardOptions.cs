using Microsoft.Extensions.DependencyInjection;

using Switchboard.Abstractions;
using Switchboard.Publishers;

namespace Switchboard.Options;

public sealed class SwitchboardOptions
{
    internal ServiceDescriptor? NotificationPublisher { get; private set; }

    /// <summary>
    /// Starts every handler without waiting for the previous one to finish, then waits for all of them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Handlers share one DI scope.</b> Scoped services are the same instance in every handler
    /// and must tolerate concurrent use. An EF Core <c>DbContext</c> does not: two handlers using
    /// the same one can fail with "A second operation was started on this context instance".
    /// Use <c>IDbContextFactory&lt;TContext&gt;</c> in those handlers, or publish sequentially.
    /// </para>
    /// <para>
    /// <b>Concurrent, not parallel.</b> Handlers are started one after another on the calling
    /// thread, and each runs until its first incomplete <c>await</c>. Synchronous work before that
    /// point delays every handler after it.
    /// </para>
    /// </remarks>
    public SwitchboardOptions PublishConcurrently() => UseNotificationPublisher<TaskWhenAllPublisher>();

    /// <summary>
    /// Runs handlers one at a time in registration order; a failing handler doesn't stop the ones after it.
    /// The same as the default, chosen explicitly.
    /// </summary>
    public SwitchboardOptions PublishSequentially() => UseNotificationPublisher<ForeachAwaitAllPublisher>();

    /// <summary>
    /// Runs handlers one at a time in registration order and stops at the first failure.
    /// </summary>
    /// <remarks>
    /// Registration order then decides which handlers run: a failing handler registered early
    /// keeps every handler after it from running, even unrelated ones.
    /// </remarks>
    public SwitchboardOptions PublishSequentiallyStoppingOnFailure() => UseNotificationPublisher<ForeachAwaitPublisher>();

    /// <summary>
    /// Uses a custom <see cref="INotificationPublisher"/>, registered as a singleton. It must follow the contract documented there.
    /// </summary>
    public SwitchboardOptions UseNotificationPublisher<TPublisher>()
        where TPublisher : class, INotificationPublisher
    {
        NotificationPublisher = ServiceDescriptor.Singleton<INotificationPublisher, TPublisher>();
        return this;
    }
}
