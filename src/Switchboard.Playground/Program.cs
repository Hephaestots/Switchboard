using System.Collections;
using System.Reflection;

using Microsoft.Extensions.DependencyInjection;

using Switchboard;
using Switchboard.Abstractions;
using Switchboard.Options;
using Switchboard.Playground.Notifications;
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

// One notification, three handlers (registered email, audit, stats; email fails), once per publisher.
// Each run gets its own container, because the publisher is a registration.
await PublishUserCreatedAsync("no AddSwitchboard: fallback ForeachAwaitAllPublisher", configure: null);
await PublishUserCreatedAsync("PublishSequentiallyStoppingOnFailure: ForeachAwaitPublisher", o => o.PublishSequentiallyStoppingOnFailure());
await PublishUserCreatedAsync("PublishConcurrently: TaskWhenAllPublisher", o => o.PublishConcurrently());

static async Task PublishUserCreatedAsync(string label, Action<SwitchboardOptions>? configure)
{
    Console.WriteLine($"--- publish with {label}");

    ServiceCollection services = new();

    if (configure is not null)
        services.AddSwitchboard(configure);

    // Registration order is the order the sequential publishers run them in.
    services.AddScoped<INotificationHandler<UserCreated>, SendWelcomeEmailHandler>();
    services.AddScoped<INotificationHandler<UserCreated>, WriteAuditLogHandler>();
    services.AddScoped<INotificationHandler<UserCreated>, UpdateStatsHandler>();

    await using var serviceProvider = services.BuildServiceProvider(validateScopes: true);
    await using var scope = serviceProvider.CreateAsyncScope();

    IPublisher publisher = new Mediator(scope.ServiceProvider);

    try
    {
        await publisher.PublishAsync(new UserCreated(42));
        Console.WriteLine("  => all handlers succeeded");
    }
    catch (AggregateException ex)
    {
        // The publisher contract: failures always arrive as an AggregateException, even just one.
        foreach (var inner in ex.Flatten().InnerExceptions)
            Console.WriteLine($"  => failed: {inner.GetType().Name}: {inner.Message}");
    }
}

// Playground-only diagnostic: peeks at the internal per-response wrapper caches by reflection.
// Each entry is created by the GetOrAdd factory, so "counts unchanged after round 2" means
// the factory (and its MakeGenericType + Activator.CreateInstance) ran once per request type.
static void PrintWrapperCache()
{
    var openCache = typeof(Mediator).Assembly.GetType("Switchboard.Wrappers.RequestHandlerWrapperCache`1")
        ?? throw new InvalidOperationException("RequestHandlerWrapperCache<> not found; was it renamed or moved?");

    foreach (var responseType in new[] { typeof(string), typeof(Unit) })
    {
        var field = openCache.MakeGenericType(responseType).GetField("Wrappers", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("RequestHandlerWrapperCache<>.Wrappers not found; was the field renamed?");

        var cache = (IDictionary)field.GetValue(null)!;
        var keys = string.Join(", ", cache.Keys.Cast<Type>().Select(t => t.Name));

        Console.WriteLine($"wrapper cache <{responseType.Name}>: {cache.Count} entries ({keys})");
    }
}
