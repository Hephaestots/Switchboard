# Switchboard

An in-process mediator for .NET 11 / C# 15, in the spirit of MediatR: requests with one handler, notifications with many, pipeline behaviors, then a source generator and queued messaging.

**This is a learning project.** The goal is for me to understand the foundations by building them myself, not to get finished code fast.

Build plan (nine steps, each with goals, review points, "done when" checks and reading): https://claude.ai/artifact/7XWpGmsio3JebsA1S8kG5X

## How to work with me

- **I write the library code.** Don't implement `src/Switchboard` features unless I explicitly ask. Review, explain, give hints, sketch signatures or skeletons with the body left to me, and ask guiding questions.
- **Explain the why.** For every review comment, say what breaks and when (a concrete scenario), not just "do X".
- **Order review findings by severity:** bugs first, then design, then style.
- Small mechanical clean-ups (moving files, renaming, deleting experiments) are fine to do when I ask.
- Playground code and test scaffolding can be written for me when asked.
- Don't skip ahead in the plan. If I ask to jump steps, point out what the earlier step teaches that the later one depends on, then let me decide.
- Keep answers focused; I'm comfortable with C# and DI basics.

## Environment

- Windows, Visual Studio 2026, repo at `C:\dev\switchboard`. No WSL needed.
- .NET 11 SDK pinned by `global.json` (11.0.100, rollForward latestFeature).
- `Directory.Build.props` sets for every project: `net11.0`, `Nullable`, `ImplicitUsings`, `LangVersion latest`, `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, `UseArtifactsOutput`.
- Build output goes to `artifacts/` (gitignored). Don't set `OutDir`.
- `.editorconfig` code-style rules are enforced at build, so style violations are errors.

## Commands

```powershell
dotnet build
dotnet run --project src/Switchboard.Playground
```

## Layout

```
Switchboard.slnx
src/
  Switchboard/                core library
    Abstractions/             contracts only: IRequest<T>, IRequest, IRequestHandler<,>, ISender, Unit
    Mediator.cs               ISender implementation
  Switchboard.Playground/     console app for trying things
    Requests/GetDog.cs        sample request + handler
```

Planned later: `tests/Switchboard.Tests` (step 5), `benchmarks/Switchboard.Benchmarks` (step 6), `src/Switchboard.SourceGenerator` (step 7, targets netstandard2.0).

## Conventions and decisions so far

- `Abstractions/` holds contracts only. Samples and experiments live in the Playground.
- Async methods are suffixed `Async` (`HandleAsync`, `SendAsync`).
- `ValueTask<T>` on the hot path, not `Task<T>`.
- `IRequest<TResponse>` is empty on purpose: it only carries the response type so `SendAsync(new GetDog())` infers `TResponse`. **No `out` on `TResponse`**: variance would let `SendAsync<object>(new GetDog())` compile while no `IRequestHandler<GetDog, object>` exists.
- `ISender.SendAsync<TResponse>(IRequest<TResponse>, CancellationToken = default)`: takes the interface, not a generic `TRequest`, because C# doesn't infer type arguments from constraints. The cost is that the concrete request type is only known at runtime (`request.GetType()`), which is what the wrapper solves.
- `IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse>`. The handler's `CancellationToken` has no default; only `ISender` has one.
- Commands without a result use `IRequest` (= `IRequest<Unit>`); `Unit` is a `readonly record struct` with `Unit.Value`.
- Microsoft DI ignores variance when resolving: a handler for a base type is not found for derived types unless registration/dispatch does it deliberately (relevant for step 2).

## Current status

- **Step 0 (scaffold):** done, committed.
- **Step 1 (requests):** in progress. The naive reflection-based `Mediator.SendAsync` is done and reviewed (prints `Woof!` for `GetDog`); keep it as the known-good baseline for the wrapper.

What the naive version settled:

- A missing handler throws a clear `InvalidOperationException`.
- `Invoke(handler, BindingFlags.DoNotWrapExceptions, null, args, null)` so handler exceptions aren't wrapped in `TargetInvocationException`. That flag belongs on `Invoke`, not `GetMethod`: as a lookup filter without `Public`/`Instance` it matches nothing and returns null.
- `GetMethod(nameof(IRequestHandler<,>.HandleAsync))!`: the method always exists on the closed interface, so `!` rather than a manual throw.
- `SendAsync` isn't `async`; it unboxes and returns the handler's `ValueTask<TResponse>` (`Invoke`'s result is `!` because a struct return is always boxed, never null).
- Playground: `BuildServiceProvider(validateScopes: true)`, the root provider and an `AsyncScope` both `await using`, the mediator built from `scope.ServiceProvider` and typed as `ISender`.

**Next in step 1:** replace per-call reflection with a cached wrapper:

- abstract `RequestHandlerWrapper<TResponse>` with `Handle(IRequest<TResponse>, IServiceProvider, CancellationToken)`
- `RequestHandlerWrapperImpl<TRequest, TResponse>` that resolves `IRequestHandler<TRequest, TResponse>` and calls it with no reflection
- `static ConcurrentDictionary<Type, object>` keyed by `request.GetType()`, filled once via `MakeGenericType` + `Activator.CreateInstance`

Open question for me: why is casting `IRequest<TResponse>` to `TRequest` inside the wrapper safe?

Step 1 "done when": two request types dispatch correctly; a missing handler throws a clear exception; reflection runs once per request type.

## Roadmap

1. Requests and responses (in progress)
2. Notifications + publisher strategies (sequential / `Task.WhenAll`)
3. Pipeline behaviors (open generics, onion order, short-circuit); maybe C# 15 unions for results
4. `AddSwitchboard` DI registration and assembly scanning
5. xUnit tests through the public API
6. BenchmarkDotNet against MediatR and a direct call
7. Incremental source generator, reflection-free, compile-time diagnostics
8. Queued notifications (Channels), retries, envelope, outbox, tracing, streaming
