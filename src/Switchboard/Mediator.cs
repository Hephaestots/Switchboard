using Switchboard.Abstractions;
using Switchboard.Wrappers;

namespace Switchboard;

public sealed class Mediator(IServiceProvider serviceProvider) : IMediator
{
    // Not async: a missing handler, or a handler that throws before its first await, throws from this call
    // rather than faulting the returned ValueTask.
    public ValueTask<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wrapper = RequestHandlerWrapperCache<TResponse>.Get(request.GetType());

        return wrapper.HandleAsync(
            request, 
            serviceProvider, 
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask PublishAsync(INotification notification, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);

        var wrapper = NotificationHandlerWrapperCache.Get(notification.GetType());

        return wrapper.DispatchAsync(
            notification, 
            serviceProvider, 
            cancellationToken);
    }
}