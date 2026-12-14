using Microsoft.Extensions.DependencyInjection;

using Switchboard;
using Switchboard.Abstractions;
using Switchboard.Playground.Requests;

// Service collection
ServiceCollection services = new();

// Register the request handler with the service collection
services.AddScoped<IRequestHandler<GetDog, string>, GetDogHandler>();

// Build service provider
await using ServiceProvider serviceProvider = services.BuildServiceProvider(validateScopes: true);

await using var scope = serviceProvider.CreateAsyncScope();

// Create a mediator instance
ISender sender = new Mediator(scope.ServiceProvider);

var response = await sender.SendAsync(new GetDog(), CancellationToken.None);

Console.WriteLine(response);
