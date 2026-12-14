using System.Reflection;

using Switchboard.Abstractions;

namespace Switchboard;

public sealed class Mediator(IServiceProvider serviceProvider) : ISender
{
    public ValueTask<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        var handlerType = typeof(IRequestHandler<,>).MakeGenericType(request.GetType(), typeof(TResponse));

        var handler = serviceProvider.GetService(handlerType) ?? 
            throw new InvalidOperationException($"No handler registered for {request.GetType().Name}. Expected {handlerType.Name}.");

        var method = handlerType.GetMethod(nameof(IRequestHandler<,>.HandleAsync))!;

        var result = method.Invoke(handler, BindingFlags.DoNotWrapExceptions, binder: null, [request, cancellationToken], culture: null)!;

        return (ValueTask<TResponse>)result;
    }
}
