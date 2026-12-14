namespace Switchboard.Abstractions;

/// <summary>Sends a request to its single handler.</summary>
public interface ISender
{
    ValueTask<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
}
