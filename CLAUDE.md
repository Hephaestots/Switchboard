# Switchboard

An in-process mediator for .NET 11 / C# 15, in the spirit of MediatR: requests with one handler, notifications with many, pipeline behaviors, then a source generator and queued messaging.

**This is a learning project.** The goal is for me to understand the foundations by building them myself, not to get finished code fast.

Build plan (nine steps, each with goals, review points, "done when" checks and reading): https://claude.ai/artifact/7XWpGmsio3JebsA1S8kG5X

## How to work with me

- **I write the library code.** Don't implement `src/Switchboard` features unless I explicitly ask. Review, explain, give hints, sketch signatures or skeletons with the body left to me, and ask guiding questions.
- **Handing library code to Claude:** only when I explicitly ask for that piece, and I review it with you afterwards (a walkthrough of the non-obvious parts) so I can explain it before merging. Commits for that code carry the `Co-Authored-By` line; that's expected, not a violation of the rule above.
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
    Abstractions/             contracts only: IRequest<T>, IRequest, IRequestHandler<,>, ISender, Unit,
                              INotification, INotificationHandler<>, IPublisher, IMediator, INotificationPublisher (its XML doc holds the publisher contract)
    Mediator.cs               IMediator implementation: null check, cache lookup, dispatch (send and publish)
    SwitchboardServiceCollectionExtensions.cs   AddSwitchboard(options): registers the chosen INotificationPublisher (provisional, step 4 owns DI)
    Options/SwitchboardOptions.cs   PublishSequentially / PublishSequentiallyStoppingOnFailure / PublishConcurrently / UseNotificationPublisher<T>
    Publishers/               internal INotificationPublisher implementations:
      ForeachAwaitAllPublisher.cs   sequential, every handler runs, failures collected (the default, also used when none is registered)
      ForeachAwaitPublisher.cs      sequential, stops at the first failure
      TaskWhenAllPublisher.cs       concurrent (Task.WhenAll), failures collected
      PublishOutcome.cs             internal static: the contract's outcome rules (IsCancellation, Failure, ThrowIfAny) in one place
    Wrappers/                 internal; the only reflection is in the two *Cache classes
      RequestHandlerWrapperCache.cs   static <TResponse>: per-response wrapper cache
      RequestHandlerWrapper.cs        abstract RequestHandlerWrapper<TResponse>
      RequestHandlerWrapperImplementation.cs   sealed <TRequest, TResponse>: typed handler call
      NotificationHandlerWrapperCache.cs       static, non-generic: one cache for all notification types; hierarchy walk, builds one handler group per reached type
      NotificationHandlerGroup.cs              abstract <TNotification>: Resolve(sp, list) appends a group's handlers
      ExactNotificationHandlerGroup.cs         sealed <TNotification>: handlers registered for the exact type, unwrapped
      VariantNotificationHandlerGroup.cs       sealed <TNotification, TBase>: base-type handlers, each wrapped in a nested VariantHandler adapter
      NotificationHandlerWrapper.cs            abstract, non-generic
      NotificationHandlerWrapperImplementation.cs   sealed <TNotification>(groups): resolves all handlers up front + publisher, casts once
  Switchboard.Playground/     console app for trying things
    Requests/GetDog.cs        request + handler (IRequest<string>)
    Requests/PetDog.cs        command + handler (IRequest = IRequest<Unit>)
    Requests/GetCat.cs        request with no handler, shows the missing-handler exception
    Notifications/UserCreated.cs   notification + 3 handlers in registration order: email (fails after an await), audit (async), stats (sync)
    Program.cs                sends each request type twice, then publishes UserCreated with each publisher; prints the per-response wrapper caches via reflection (reads `Switchboard.Wrappers.RequestHandlerWrapperCache`1` and its private static `Wrappers` field by name)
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
- Reflection lesson from the hierarchy walk: `Activator.CreateInstance(type, someArray)` with an array of reference types passes each element as a separate constructor argument (`params object?[]` + array covariance), so wrap it: `[array]` (not `[..array]`). A typed array for a runtime element type comes from `Array.CreateInstance(elementType, n)`. That overload also only finds public constructors.
- Reflection lessons from the naive version: `BindingFlags.DoNotWrapExceptions` belongs on `Invoke`, not `GetMethod` (as a lookup filter it matches nothing); `!` is a promise to the compiler, so a wrong one fails at the next use, not where the mistake is.
- Private static readonly fields are PascalCase (`.editorconfig`), e.g. the caches' `Wrappers`.
- **Notifications.** `INotificationHandler<in TNotification>.HandleAsync(TNotification, CancellationToken)` returns `ValueTask`; the token has no default (a forgotten token must be a compile error). Each returned `ValueTask` is consumed exactly once; only `TaskWhenAllPublisher` converts it to a `Task`. `IPublisher.PublishAsync(INotification, CancellationToken = default)` takes the interface, like `SendAsync`, so dispatch is always on `notification.GetType()` (a generic `TNotification` would resolve handlers for the *static* type and silently find none). Zero handlers is not an error: resolving `IEnumerable<>` never returns null.
- **Notification wrapper cache is non-generic.** The request cache is generic only so each `TResponse` gets exactly typed values; notifications have no response type, so one `ConcurrentDictionary<Type, NotificationHandlerWrapper>` does. The typed wrapper resolves `GetServices<INotificationHandler<TNotification>>()` (the `Type` overload already wraps in `IEnumerable<>`; passing `IEnumerable<...>` to it resolves `IEnumerable<IEnumerable<...>>`) and hands the handlers to the `INotificationPublisher`.
- **`INotificationPublisher` has one generic method** (`PublishAsync<TNotification>(handlers, notification, ct)`): the wrapper knows `TNotification`, so the publisher gets typed handlers without an executor/delegate type (cost: a generic virtual call; measure in step 6). A synchronous throw in a handler is captured by calling it inside an `async` method. One interface, one class per behaviour (not one interface with a method per behaviour), so custom publishers implement one method and new behaviours (e.g. step 8's queued publishing) are new classes, not interface changes.
- **Publisher contract** (on `INotificationPublisher`, since the compiler can't enforce it): zero handlers succeeds; outcomes go through the returned `ValueTask`; failures always surface as `AggregateException`, even for one (nested publishes nest aggregates, use `Flatten()`); cancellation of the caller's token with no failure throws the `OperationCanceledException` unwrapped, while a handler's own OCE with the token not cancelled is a failure.
- **Default is "every handler runs"** (`ForeachAwaitAllPublisher`): handlers shouldn't know about each other, and with stop-at-first a broken email handler registered earlier keeps the audit handler from running. The default is defined in one place only, the wrapper's fallback (`?? ForeachAwaitAllPublisher.Instance`): `AddSwitchboard` registers a publisher only when one is chosen, so the default can't drift between "called `AddSwitchboard()`" and "didn't" (the PR #8 review found it defined twice). `new Mediator(sp)` publishes without any registration.
- **Polymorphic dispatch lives in the wrapper, not in registration.** On a cache miss, `NotificationHandlerWrapperCache` computes the closed `INotificationHandler<X>` types for the notification, most-derived first: the type, its base classes implementing `INotification`, its `INotification`-derived interfaces, then `INotification` (a catch-all). Each publish resolves every group: exact handlers as is, base-type handlers through the `VariantHandler` adapter. Consequences: step 4's scanning must **not** also register base handlers for derived types (they'd run twice); order is "most-derived group first, registration order within a group"; duplicates are documented on `IPublisher`, not deduplicated; step 7 can compute the same type list at compile time. Chosen over exact-type-only (a catch-all handler would silently never run) and over registration-time expansion (MediatR's; only covers scanned types, and step 4 doesn't exist yet).
  - **Structs need no special case** (thanks to the adapter): they reach their interfaces' handlers and the catch-all, boxed for those calls. Variance would not have worked for them (it only converts reference types), which was the reason for an earlier "exact type only" rule.
  - **Interface order is imposed** (`GetInterfaces()` has none): more inherited interfaces first (an interface always inherits strictly more than the ones it extends; the converse doesn't hold, so unrelated interfaces are ordered by depth too, which is allowed), ties by ordinal assembly-qualified name (full names can collide across assemblies; ordinal so culture, e.g. Turkish dotted/dotless I, can't change it).
  - **Handlers are resolved up front** into one flat `List`, before the publisher runs (`DispatchAsync` isn't async): a handler that can't be resolved throws from `PublishAsync` before any handler has run, instead of faulting the task halfway. A flat list over an array of arrays: the publishers need no group boundaries, and they'd flatten it anyway.
  - **Each registration runs once, through the interface it was registered under.** Calling a base-type handler through `INotificationHandler<TNotification>` (variance) lets the runtime pick the implementation: a class implementing the exact type ran that method for its `INotification` registration too, and a class implementing two unrelated variant matches (`IAuditable`, `IUserEvent`) ran whichever interface it *declares first*. So base-type groups wrap each handler in `VariantHandler`, which calls through `INotificationHandler<TBase>`. Cost: one allocation per base-type handler per publish; exact handlers aren't wrapped.
  - **At-least-once is the user's concern, library-made duplicates are ours.** Retries after a failure and crashes after a commit rerun handlers, and nothing in-process can prevent that, so `IPublisher` tells users to make persisting handlers idempotent. But the library must never add duplicates or wrong calls of its own (the reason for the adapter).
- **Publishers take `IReadOnlyList<INotificationHandler<T>>`**, not `IEnumerable<>`: the wrapper already resolves everything up front into a `List`, and a lazy sequence was a bug class (a publisher sizing an array had to count or materialize it, and could enumerate side effects twice). The type now rules it out; step 7's generated code can pass an array.
- **Outcome rules live in `PublishOutcome`** (internal): classification (`IsCancellation`: an OCE counts as the cancellation only while the caller's token is cancelled), shape (`Failure`: always `AggregateException`, returned so `throw` stays visible at the call site; a `void` throwing helper inside a catch inside a loop reads as if the loop continues), precedence (`ThrowIfAny`: failures, then the cancellation unwrapped via `ExceptionDispatchInfo`). Custom publishers follow the doc on `INotificationPublisher` instead.
- **Cancellation wins.** The wrapper returns `ValueTask.FromCanceled` for an already-cancelled token before resolving, so no handler is even constructed (resolving runs constructors); returned, not thrown, so the caller sees it like a publisher's cancellation. All three publishers still check the token once before any handler (the contract applies to custom publishers too) (and again before each further handler starts: between handlers in the sequential ones, in the start loop of `TaskWhenAllPublisher`, which then awaits the handlers already started and reports the publish as cancelled), so a publish whose token is already cancelled throws `OperationCanceledException` even with zero handlers, and calls no handler (settled after the PR #8 review found `TaskWhenAllPublisher` throwing where the sequential ones succeeded), so a handler that ignores the token can't do its side effect after the caller cancelled. `ForeachAwaitAllPublisher` `break`s on cancellation instead of skipping each remaining handler one by one.
- **No `Task.Run` per handler** in `TaskWhenAllPublisher`: it would cost a thread-pool hop per handler (most are I/O) and expose shared scoped services to real multi-threaded access even in their synchronous parts. A CPU-heavy handler can call `Task.Run` itself.
- .NET 11's shared framework includes `Microsoft.Extensions.DependencyInjection.Abstractions`, so the library needs no package reference for it.
- Playground uses `BuildServiceProvider(validateScopes: true)`, `await using` for the root provider and an `AsyncScope`, and the mediator is built from `scope.ServiceProvider` and typed as `ISender`.

## Current status

- **Step 0 (scaffold):** done, committed.
- **CI and Claude review:** set up (PRs #1, #2, #4, #5).
- **Step 1 (requests):** done, merged to `main` (PR #3). All "done when" checks pass in the Playground: `GetDog` and `PetDog` dispatch; `GetCat` throws `No handler registered for GetCat. Expected IRequestHandler<GetCat, String>.`; the wrapper cache holds 2 entries after sending each type twice.
- **Step 2 (notifications):** done, merged to `main` (PR #8). `ForeachAwaitAllPublisher` (default), `ForeachAwaitPublisher` and `TaskWhenAllPublisher` behave as described with a failing handler; dispatch reaches base-type, interface and catch-all handlers (see conventions); outcome rules (failures win, cancellation unwrapped, a handler's own OCE is a failure) checked in all three.

Known, accepted for now:

- `SendAsync` isn't `async`, so a missing handler, or a handler that throws before its first `await`, throws from the call instead of faulting the returned `ValueTask` (same as MediatR). Only visible when a send is started and awaited later; `TaskWhenAllPublisher` captures it with an `async` invoke; revisit for behaviors in step 3.
- A missing handler still caches its wrapper (it's created before the handler lookup). Harmless.
- `AddSwitchboard` and `SwitchboardOptions` were written ahead of the plan during step 2, only to choose a publisher. They're provisional, not stable public API: step 4 owns DI and decides how `IMediator`, `ISender`, `IPublisher`, handlers and the publisher are registered, with which lifetimes, and how scanning works. It may reshape or replace the options methods (`PublishConcurrently()` etc.) to fit. Until then `new Mediator(sp)` works without them (the fallback publisher).
- Per-publish cost (one `List`, a `GetServices` per handler group including the always-present `INotification` catch-all, one `VariantHandler` per base-type handler, plus the publisher lookup): accepted for now; record a baseline in step 6 before optimising.

**Now: step 3 (pipeline behaviors)** on branch `step-3-pipeline-behaviors`. Goal: cross-cutting code (logging, validation, transactions) wraps every request handler without the handler knowing.

I write (library):

1. Contracts in `Abstractions/`: `delegate ValueTask<TResponse> RequestHandlerDelegate<TResponse>(...)` (the "next" step) and `IPipelineBehavior<in TRequest, TResponse> where TRequest : IRequest<TResponse>` with `HandleAsync(request, next, cancellationToken)`.
2. In `RequestHandlerWrapperImplementation`: resolve the behaviors for `<TRequest, TResponse>`, fold them in reverse around the handler call into one delegate, and invoke it. Registration order is execution order (first registered = outermost).

Playground (can be written for me):

- `LoggingBehavior<,>`: logs the request name and elapsed time; registered as an open generic, `services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>))`.
- `ValidationBehavior<,>`: rejects requests that fail a simple rule, without calling `next`.
- `TransactionBehavior<,>`: only for requests marked with a Playground `ICommand` marker, through a generic constraint.
- Registration stays manual in the Playground: step 4 owns `AddSwitchboard` and scanning.

Decide and discuss:

- Why registration order becomes execution order, and why that matters (validation outside or inside the transaction?).
- Short-circuiting: returning without calling `next()` (validation, caching).
- Does `next` take the `CancellationToken` (so a behavior can pass a linked or timeout token down) or capture it? A delegate with no parameters captures it per send.
- Closures in the fold allocate per send (one per behavior); worth optimizing now or after step 6's baseline?
- How an open-generic registration plus a generic constraint lets DI skip a behavior for some requests (and what happens when the constraint isn't met: MS DI skips it silently for `IEnumerable<>` resolution).
- Zero behaviors: the fold should collapse to the plain handler call (no extra delegate).
- Consistency with publish: should `SendAsync` also return a cancelled task before resolving (the handler and every behavior) when the token is already cancelled? And the accepted "`SendAsync` isn't `async`" note: a behavior that throws before its first `await` now throws from the call.
- Maybe: C# 15 unions for results (roadmap), only if it fits naturally.

Done when: console output shows behaviors nesting like an onion (enter A, enter B, handler, exit B, exit A); validation short-circuits without hitting the handler; the transaction behavior runs only for commands.
## Roadmap

1. Requests and responses (done)
2. Notifications + publisher strategies (done)
3. Pipeline behaviors (open generics, onion order, short-circuit); maybe C# 15 unions for results
4. `AddSwitchboard` DI registration and assembly scanning (replaces the provisional `AddSwitchboard`/`SwitchboardOptions` from step 2; scanning must not also register base-type handlers for derived notifications, the wrapper already dispatches to them)
5. xUnit tests through the public API
6. BenchmarkDotNet against MediatR and a direct call
7. Incremental source generator, reflection-free, compile-time diagnostics
8. Queued notifications (Channels), retries, envelope, outbox, tracing, streaming
