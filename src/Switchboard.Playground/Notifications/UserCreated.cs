using Switchboard.Abstractions;

namespace Switchboard.Playground.Notifications;

/// <summary>A notification: any number of handlers, none of which know about each other.</summary>
public sealed record UserCreated(int UserId) : INotification;

/// <summary>Registered first, and broken: fails after its first await (an SMTP timeout, say).</summary>
public sealed class SendWelcomeEmailHandler : INotificationHandler<UserCreated>
{
    public async ValueTask HandleAsync(UserCreated notification, CancellationToken cancellationToken)
    {
        Console.WriteLine($"  email: start (user {notification.UserId})");
        await Task.Delay(30, cancellationToken);
        throw new InvalidOperationException("SMTP server timed out.");
    }
}

/// <summary>Registered second: the handler a broken email handler shouldn't be able to block.</summary>
public sealed class WriteAuditLogHandler : INotificationHandler<UserCreated>
{
    public async ValueTask HandleAsync(UserCreated notification, CancellationToken cancellationToken)
    {
        Console.WriteLine("  audit: start");
        await Task.Delay(10, cancellationToken);
        Console.WriteLine($"  audit: done (user {notification.UserId} recorded)");
    }
}

/// <summary>Registered third, and synchronous: returns a completed <see cref="ValueTask"/> without allocating.</summary>
public sealed class UpdateStatsHandler : INotificationHandler<UserCreated>
{
    public ValueTask HandleAsync(UserCreated notification, CancellationToken cancellationToken)
    {
        Console.WriteLine("  stats: done (synchronously)");
        return ValueTask.CompletedTask;
    }
}
