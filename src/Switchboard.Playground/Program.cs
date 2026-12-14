using System.Collections;
using System.Reflection;

using Microsoft.Extensions.DependencyInjection;

using Switchboard;
using Switchboard.Abstractions;
using Switchboard.Playground.Requests;

// Service collection
ServiceCollection services = new();

// Register the request handlers with the service collection (GetCat deliberately has none)
services.AddScoped<IRequestHandler<GetDog, string>, GetDogHandler>();
services.AddScoped<IRequestHandler<PetDog, Unit>, PetDogHandler>();

// Build service provider
await using ServiceProvider serviceProvider = services.BuildServiceProvider(validateScopes: true);

await using var scope = serviceProvider.CreateAsyncScope();

// Create a mediator instance
ISender sender = new Mediator(scope.ServiceProvider);

// Two request types, each sent twice: the wrapper cache should end up with one entry per type.
for (var i = 1; i <= 2; i++)
{
    Console.WriteLine($"--- round {i}");
    Console.WriteLine(await sender.SendAsync(new GetDog()));
    await sender.SendAsync(new PetDog("Rex"));
    PrintWrapperCache();
}

// A request with no registered handler should fail with a clear message.
try
{
    await sender.SendAsync(new GetCat());
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"--- missing handler: {ex.Message}");
}

// Playground-only diagnostic: peeks at Mediator's private static wrapper cache by reflection.
// Each entry is created by the GetOrAdd factory, so "count stays at 2 after round 2" means
// the factory (and its MakeGenericType + Activator.CreateInstance) ran once per request type.
static void PrintWrapperCache()
{
    var field = typeof(Mediator).GetField("Wrappers", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new InvalidOperationException("Mediator.Wrappers not found; was the cache field renamed?");

    var cache = (IDictionary)field.GetValue(null)!;
    var keys = string.Join(", ", cache.Keys.Cast<Type>().Select(t => t.Name));

    Console.WriteLine($"wrapper cache: {cache.Count} entries ({keys})");
}
