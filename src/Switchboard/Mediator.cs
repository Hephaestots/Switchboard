using Switchboard.Abstractions;

namespace Switchboard;

public sealed class Mediator(IServiceProvider serviceProvider) : ISender
{
    public async ValueTask<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        var handlerType = typeof(IRequestHandler<,>).MakeGenericType(request.GetType(), typeof(TResponse));

        var handler = serviceProvider.GetService(handlerType) ?? 
            throw new InvalidOperationException($"No handler registered for {request.GetType().Name}. Expected {handlerType.Name}.");

        var method = handlerType.GetMethod("HandleAsync") ?? 
            throw new NullReferenceException($"No HandleAsync method found for handler type {handlerType.Name}");

        var result = method.Invoke(handler, [request, cancellationToken])!;

        return await (ValueTask<TResponse>)result;
    }
}
