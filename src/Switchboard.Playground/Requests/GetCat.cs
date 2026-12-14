using Switchboard.Abstractions;

namespace Switchboard.Playground.Requests;

/// <summary>Deliberately has no handler registered, to show the missing-handler exception.</summary>
public sealed record GetCat : IRequest<string>;
