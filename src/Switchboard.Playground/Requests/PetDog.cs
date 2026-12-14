using Switchboard.Abstractions;

namespace Switchboard.Playground.Requests;

/// <summary>A command: no result, so it implements <see cref="IRequest"/> (= <c>IRequest&lt;Unit&gt;</c>).</summary>
public sealed record PetDog(string Name) : IRequest;

public sealed class PetDogHandler : IRequestHandler<PetDog, Unit>
{
    public ValueTask<Unit> HandleAsync(PetDog request, CancellationToken cancellationToken)
    {
        Console.WriteLine($"{request.Name} wags its tail.");
        return ValueTask.FromResult(Unit.Value);
    }
}
