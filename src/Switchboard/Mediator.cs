using Switchboard.Abstractions;

namespace Switchboard;

public sealed class Mediator(IServiceProvider serviceProvider) : ISender
{
    // Not async: a missing handler, or a handler that throws before its first await, throws from this call
    // rather than faulting the returned ValueTask. Same as MediatR; matters when sends are started and awaited later.
    public ValueTask<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wrapper = RequestHandlerWrapperCache<TResponse>.Get(request.GetType());

        return wrapper.HandleAsync(request, serviceProvider, cancellationToken);
    }
}