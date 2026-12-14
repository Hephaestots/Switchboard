using Switchboard.Abstractions;

namespace Switchboard.Playground.Requests;

public sealed record GetDog : IRequest<string>;

public sealed class GetDogHandler : IRequestHandler<GetDog, string>
{
    public ValueTask<string> HandleAsync(GetDog request, CancellationToken cancellationToken)
        => ValueTask.FromResult("Woof!");
}
