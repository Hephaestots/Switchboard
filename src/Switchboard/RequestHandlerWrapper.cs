using Switchboard.Abstractions;

namespace Switchboard;

internal abstract class RequestHandlerWrapper<TResponse>
{
    public abstract ValueTask<TResponse> HandleAsync(
        IRequest<TResponse> request, 
        IServiceProvider serviceProvider, 
        CancellationToken cancellationToken);
}
