using System.Collections.Concurrent;

namespace Switchboard.Wrappers;

/// <summary>
/// One wrapper per concrete request type, with a separate dictionary for each <typeparamref name="TResponse"/>
/// (a static generic class gets its own statics per type argument). The values are therefore typed exactly,
/// and a request type that implements <c>IRequest&lt;&gt;</c> more than once gets a correct wrapper per response type.
/// </summary>
/// <remarks>The only reflection in the library: it runs once per request type, on a cache miss.</remarks>
internal static class RequestHandlerWrapperCache<TResponse>
{
    private static readonly ConcurrentDictionary<Type, RequestHandlerWrapper<TResponse>> Wrappers = new();

    public static RequestHandlerWrapper<TResponse> Get(Type requestType) =>
        // static: the factory captures nothing (TResponse is a type parameter, not a variable),
        // so its delegate is created once per TResponse rather than on every call.
        // Under a race the factory can run twice; GetOrAdd still stores and returns one wrapper.
        Wrappers.GetOrAdd(requestType, static requestType =>
        {
            var wrapperType = typeof(RequestHandlerWrapperImplementation<,>).MakeGenericType(requestType, typeof(TResponse));
            return (RequestHandlerWrapper<TResponse>)Activator.CreateInstance(wrapperType)!;
        });
}
