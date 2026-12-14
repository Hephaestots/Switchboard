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
.github/workflows/
  ci.yml                      required `build` check: dotnet build -c Release on every PR and push to main
  claude-review.yml           automatic Claude review on ready PRs (custom prompt lives here)
src/
  Switchboard/                core library
    Abstractions/             contracts only: IRequest<T>, IRequest, IRequestHandler<,>, ISender, Unit
    Mediator.cs               ISender implementation: null check, cache lookup, dispatch
    RequestHandlerWrapperCache.cs   internal static <TResponse>: per-response wrapper cache, the only reflection
    RequestHandlerWrapper.cs  internal abstract RequestHandlerWrapper<TResponse>
    RequestHandlerWrapperImplementation.cs   internal sealed <TRequest, TResponse>: typed handler call
  Switchboard.Playground/     console app for trying things
    Requests/GetDog.cs        request + handler (IRequest<string>)
    Requests/PetDog.cs        command + handler (IRequest = IRequest<Unit>)
    Requests/GetCat.cs        request with no handler, shows the missing-handler exception
    Program.cs                sends each type twice, prints the per-response wrapper caches via reflection (reads the private `_wrappers` field by name)
```

Planned later: `tests/Switchboard.Tests` (step 5), `benchmarks/Switchboard.Benchmarks` (step 6), `src/Switchboard.SourceGenerator` (step 7, targets netstandard2.0).

## Workflow

- **`main` is protected** (GitHub ruleset "main"): changes land only through a pull request whose `build` check (`ci.yml`) passes. No required approvals (a solo author can't approve their own PR), no force pushes, no deletion. Don't commit to `main` locally.
- **One branch per step or fix** (e.g. `step-2-notifications`), branched from `origin/main`. Open the PR as a draft while iterating; mark it ready to get a review.
- **Claude review** (`claude-review.yml`) runs on ready, same-repo PRs: findings inline on the exact lines (**Bug** / **Design** / **Style**) plus one `## Claude review` summary that each push updates. It follows "How to work with me", comments only, never approves or merges, and isn't a required check.
- **I merge.** Claude may push branches and open PRs when asked, but never merges.
- **Changing `claude-review.yml`:** its own PR is never reviewed (the action only runs a workflow file identical to `main`'s). After merging, trigger a review on another open PR with a new commit (e.g. merging `main` into it); reopening right after the merge can reuse a stale merge ref and fail.
- **Auth:** the `CLAUDE_CODE_OAUTH_TOKEN` repo secret, from `claude setup-token` on my Claude subscription, so reviews count against my plan's usage limits. Actions minutes are free (public repo).

## Conventions and decisions so far

- `Abstractions/` holds contracts only. Samples and experiments live in the Playground.
- Async methods are suffixed `Async` (`HandleAsync`, `SendAsync`).
- `ValueTask<T>` on the hot path, not `Task<T>`.
- `IRequest<TResponse>` is empty on purpose: it only carries the response type so `SendAsync(new GetDog())` infers `TResponse`. **No `out` on `TResponse`**: variance would let `SendAsync<object>(new GetDog())` compile while no `IRequestHandler<GetDog, object>` exists.
- `ISender.SendAsync<TResponse>(IRequest<TResponse>, CancellationToken = default)`: takes the interface, not a generic `TRequest`, because C# doesn't infer type arguments from constraints. The cost is that the concrete request type is only known at runtime (`request.GetType()`), which is what the wrapper solves.
- `IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse>`. The handler's `CancellationToken` has no default; only `ISender` has one.
- Commands without a result use `IRequest` (= `IRequest<Unit>`); `Unit` is a `readonly record struct` with `Unit.Value`.
- Microsoft DI ignores variance when resolving: a handler for a base type is not found for derived types unless registration/dispatch does it deliberately (relevant for step 2).
- **Dispatch via a cached wrapper.** `SendAsync` does `ThrowIfNull(request)`, then `RequestHandlerWrapperCache<TResponse>.Get(request.GetType())`. The cache is a static generic class, so each `TResponse` has its own private `ConcurrentDictionary<Type, RequestHandlerWrapper<TResponse>>`: values are typed exactly (no `object`, no type check), and a type implementing `IRequest<>` twice gets a correct wrapper per response type. On a miss, `GetOrAdd`'s factory builds `RequestHandlerWrapperImplementation<TRequest, TResponse>` with `MakeGenericType` + `Activator.CreateInstance`: the only reflection in the library, kept in that one class so steps 4 and 7 only touch it. The wrapper resolves `typeof(IRequestHandler<TRequest, TResponse>)` (a type token, not reflection) and calls `HandleAsync` directly.
- **The factory is a `static` lambda using only its key and `typeof(TResponse)`** (`static requestType => ...`; it shadows `Get`'s parameter of the same name, and `static` guarantees it can't use the outer one). Type parameters aren't captures, so the compiler caches one delegate per `TResponse`: no allocation on a cache hit. `static` makes any future capture (e.g. of `request`) a build error. The `factoryArgument` overload is only needed for runtime values.
- **Why `(TRequest)request` in the wrapper is safe:** not the constraint (`TRequest : IRequest<TResponse>` only goes the other way; the wrapper's parameter would accept any `IRequest<TResponse>`), but the cache invariant: the wrapper's `TRequest` *is* the key `request.GetType()`, and `Mediator` only ever hands it that same request. That's why the wrappers are `internal`.
- Wrapper methods follow the `Async` convention (`HandleAsync`); the abstract base and the implementation have distinct names so `typeof(X<,>)` can't silently pick the wrong one.
- Reflection lessons from the naive version: `BindingFlags.DoNotWrapExceptions` belongs on `Invoke`, not `GetMethod` (as a lookup filter it matches nothing); `!` is a promise to the compiler, so a wrong one fails at the next use, not where the mistake is.
- Playground uses `BuildServiceProvider(validateScopes: true)`, `await using` for the root provider and an `AsyncScope`, and the mediator is built from `scope.ServiceProvider` and typed as `ISender`.

## Current status

- **Step 0 (scaffold):** done, committed.
- **CI and Claude review:** set up (PRs #1, #2, #4, #5).
- **Step 1 (requests):** done, merged to `main` (PR #3). All "done when" checks pass in the Playground: `GetDog` and `PetDog` dispatch; `GetCat` throws `No handler registered for GetCat. Expected IRequestHandler<GetCat, String>.`; the wrapper cache holds 2 entries after sending each type twice.

Known, accepted for now:

- `SendAsync` isn't `async`, so a missing handler, or a handler that throws before its first `await`, throws from the call instead of faulting the returned `ValueTask` (same as MediatR). Only visible when a send is started and awaited later; revisit for step 2's `Task.WhenAll` publisher.
- A missing handler still caches its wrapper (it's created before the handler lookup). Harmless.

**Next: step 2 (notifications), not started.** Branch `step-2-notifications` from `origin/main`. Goal: `PublishAsync(new UserCreated(42))` runs every registered handler for that notification, with a chosen strategy.

I write (library):

1. Contracts in `Abstractions/`: `INotification`, `INotificationHandler<in TNotification>` (`HandleAsync(TNotification, CancellationToken)`), `IPublisher` (`PublishAsync`), and `IMediator : ISender, IPublisher`; `Mediator` implements `IMediator`.
2. A notification wrapper cached per notification type, like step 1 (one reflection call per type), resolving `IEnumerable<INotificationHandler<TNotification>>`.
3. `INotificationPublisher` strategy with two implementations:
   - `ForeachAwaitPublisher`: sequential, in registration order, stops at the first exception.
   - `TaskWhenAllPublisher`: parallel, surfaces every failure.

Playground (can be written for me): one notification, three handlers, one throws; run it with both strategies.

Decide and discuss:

- Return type: `ValueTask` or `Task` for `PublishAsync` and the strategy, given `Task.WhenAll` needs tasks.
- `await Task.WhenAll(...)` rethrows only the first exception; the returned task's `.Exception` holds all of them.
- Synchronous throws (the accepted `SendAsync` behaviour above): a handler that throws before its first `await` escapes the `WhenAll` loop unless it's started inside something that captures it.
- Parallel handlers sharing a scoped service (e.g. a `DbContext`) will break.
- Zero handlers is not an error.
- Polymorphic dispatch: should a handler for a base notification receive derived ones? (Microsoft DI ignores variance, see conventions.)

Done when: both strategies behave as described with a failing handler; sequential order matches registration order.

## Roadmap

1. Requests and responses (done)
2. Notifications + publisher strategies (sequential / `Task.WhenAll`)
3. Pipeline behaviors (open generics, onion order, short-circuit); maybe C# 15 unions for results
4. `AddSwitchboard` DI registration and assembly scanning
5. xUnit tests through the public API
6. BenchmarkDotNet against MediatR and a direct call
7. Incremental source generator, reflection-free, compile-time diagnostics
8. Queued notifications (Channels), retries, envelope, outbox, tracing, streaming
