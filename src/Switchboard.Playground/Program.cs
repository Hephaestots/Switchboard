using Microsoft.Extensions.DependencyInjection;

using Switchboard;
using Switchboard.Abstractions;
using Switchboard.Playground.Requests;

// Service collection
ServiceCollection services = new();

// Register the request handler with the service collection
services.AddScoped<IRequestHandler<GetDog, string>, GetDogHandler>();

// Build service provider
ServiceProvider serviceProvider = services.BuildServiceProvider();

// Create a mediator instance
Mediator mediator = new(serviceProvider);

var response = await mediator.SendAsync(new GetDog(), CancellationToken.None);

Console.WriteLine(response);
