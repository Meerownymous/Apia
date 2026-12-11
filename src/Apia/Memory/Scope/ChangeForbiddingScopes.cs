using System.Linq.Expressions;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scopes of every entity there is, each visible and neither writable nor deletable.</summary>
public sealed class ChangeForbiddingScopes : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() => new ChangeForbiddingScope<T>();

    /// <summary>Entities that everyone sees and nobody changes.</summary>
    private sealed class ChangeForbiddingScope<T> : IScope<T>
    {
        public bool Includes(T entity) => true;

        public bool CanWrite(T entity) => false;

        public bool CanDelete(T entity) => false;

        public OneOf<Expression<Func<T, bool>>, None> Condition() =>
            new AlwaysTrue<T>()
                .Statement();
    }
}
