using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;

namespace Switchboard.Publishers;

/// <summary>
/// The outcome rules of the <see cref="Abstractions.INotificationPublisher"/> contract, in one place for the built-in
/// publishers. Internal: custom publishers follow the contract as documented there.
/// </summary>
internal static class PublishOutcome
{
    /// <summary>
    /// Classification: an exception is <em>the</em> cancellation only if it's an <see cref="OperationCanceledException"/>
    /// while the caller's <paramref name="cancellationToken"/> is cancelled. Anything else, including a handler's own
    /// timeout while the caller's token isn't cancelled, is a failure.
    /// </summary>
    public static bool IsCancellation(
        Exception exception,
        CancellationToken cancellationToken,
        [NotNullWhen(true)] out OperationCanceledException? canceledException)
    {
        canceledException = cancellationToken.IsCancellationRequested
            ? exception as OperationCanceledException
            : null;

        return canceledException is not null;
    }

    /// <summary>
    /// Shape: what a publisher throws for its failures, always an <see cref="AggregateException"/>, even for one.
    /// Returned rather than thrown, so the <c>throw</c> stays visible at the call site.
    /// </summary>
    public static AggregateException Failure(IEnumerable<Exception> failures) => new(failures);

    /// <summary>
    /// Precedence: failures first (as <see cref="Failure"/>), then the cancellation rethrown unwrapped with its original
    /// stack trace, otherwise return normally.
    /// </summary>
    /// <param name="failures">Null when nothing failed; never empty (callers create it on the first failure).</param>
    public static void ThrowIfAny(List<Exception>? failures, OperationCanceledException? canceledException)
    {
        if (failures is not null)
            throw Failure(failures);

        if (canceledException is not null)
            ExceptionDispatchInfo.Throw(canceledException);
    }
}
