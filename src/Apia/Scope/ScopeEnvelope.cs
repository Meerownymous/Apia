using System.Linq.Expressions;
using OneOf;

namespace Apia.Scope;

/// <summary>Answers as the given <see cref="IScope{T}"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class ScopeEnvelope<T>(IScope<T> inner) : IScope<T>
{
    public bool Includes(T entity) => inner.Includes(entity);

    public bool CanWrite(T entity) => inner.CanWrite(entity);

    public bool CanDelete(T entity) => inner.CanDelete(entity);

    public OneOf<Expression<Func<T, bool>>, None> Condition() => inner.Condition();
}
