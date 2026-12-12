using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>The entities of the given scope, none of which may be saved or removed.</summary>
public sealed class ChangeForbiddingScope<T>(IScope<T> inner) : IScope<T>
{
    public bool Includes(T entity) => inner.Includes(entity);

    public bool CanWrite(T entity) => false;

    public bool CanDelete(T entity) => false;

    public OneOf<Expression<Func<T, bool>>, None> Condition() => inner.Condition();
}
