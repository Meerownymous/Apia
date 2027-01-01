using Apia.Memory.Scope;
using OneOf;

namespace Apia.Tests.Scoping;

/// <summary>Scopes that cover no entity but this one.</summary>
public sealed class SingleEntityScopes<TEntity>(IScopes inner) : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() =>
        typeof(T) == typeof(TEntity)
            ? inner.Scope<T>()
            : new None(typeof(T));
}
