using System.Collections.Concurrent;

using Switchboard.Abstractions;

namespace Switchboard;

public sealed class Mediator(IServiceProvider serviceProvider) : ISender
{
    private static readonly ConcurrentDictionary<Type, object> Wrappers = [];

    public ValueTask<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        var wrapper = Wrappers.GetOrAdd(request.GetType(), static (requestType) =>
        {
            var wrapperType = typeof(RequestHandlerWrapperImplementation<,>).MakeGenericType(requestType, typeof(TResponse));
            return Activator.CreateInstance(wrapperType)!;
        });

        if (wrapper is not RequestHandlerWrapper<TResponse> typedWrapper)
            throw new InvalidOperationException($"Invalid wrapper type for {request.GetType().Name}.");

        return typedWrapper.HandleAsync(request, serviceProvider, cancellationToken);
    }
}
