namespace Switchboard.Abstractions;

/// <summary>
/// Marks a request that produces a <typeparamref name="TResponse"/>.
/// Empty on purpose: it only carries the response type so callers never have to spell it.
/// </summary>
public interface IRequest<TResponse> { }

/// <summary>A request with no result (a command).</summary>
public interface IRequest : IRequest<Unit> { }
