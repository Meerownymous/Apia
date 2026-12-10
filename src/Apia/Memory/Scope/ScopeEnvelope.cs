using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>A scope that answers as the one given.</summary>
public abstract class ScopeEnvelope<T>(IScope<T> inner) : IScope<T>
{
    public bool Includes(T entity) => inner.Includes(entity);

    public bool CanWrite(T entity) => inner.CanWrite(entity);

    public bool CanDelete(T entity) => inner.CanDelete(entity);

    public OneOf<Expression<Func<T, bool>>, None> Condition() => inner.Condition();
}
