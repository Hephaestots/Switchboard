using Switchboard.Abstractions;

namespace Switchboard;

internal sealed class RequestHandlerWrapperImplementation<TRequest, TResponse> : RequestHandlerWrapper<TResponse>
    where TRequest : IRequest<TResponse>
{
    public override ValueTask<TResponse> HandleAsync(
        IRequest<TResponse> request,
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken)
    {
        var handler = (IRequestHandler<TRequest, TResponse>?)serviceProvider.GetService(typeof(IRequestHandler<TRequest, TResponse>)) ??
            throw new InvalidOperationException($"No handler registered for {typeof(TRequest).Name}. Expected IRequestHandler<{typeof(TRequest).Name}, {typeof(TResponse).Name}>.");

        return handler.HandleAsync((TRequest)request, cancellationToken);
    }
}