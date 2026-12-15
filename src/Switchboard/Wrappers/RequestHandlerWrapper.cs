using Switchboard.Abstractions;

namespace Switchboard.Wrappers;

/// <summary>
/// Typed only by <typeparamref name="TResponse"/>, which is all <see cref="Mediator.SendAsync"/> knows at compile time.
/// The concrete request type lives in <see cref="RequestHandlerWrapperImplementation{TRequest, TResponse}"/>.
/// </summary>
internal abstract class RequestHandlerWrapper<TResponse>
{
    public abstract ValueTask<TResponse> HandleAsync(
        IRequest<TResponse> request,
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken);
}
