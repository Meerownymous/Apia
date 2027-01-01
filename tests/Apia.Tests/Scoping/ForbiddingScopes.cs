using Apia.Memory.Scope;
using OneOf;

namespace Apia.Tests.Scoping;

/// <summary>Scopes that forbid every kind of entity.</summary>
public sealed class ForbiddingScopes : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() => new ForbiddingScope<T>();
}
