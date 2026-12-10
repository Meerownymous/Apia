using System.Linq.Expressions;
using OneOf;

namespace Apia.Scope;

/// <summary>Answers as the given <see cref="IScope{T, TFilter}"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class ScopeEnvelope<T, TFilter> : IScope<T, TFilter>
{
    private readonly IScope<T, TFilter> inner;

    /// <summary>Answers as the one given.</summary>
    public ScopeEnvelope(IScope<T, TFilter> inner) => this.inner = inner;

    public bool Includes(T entity, TFilter filter) => inner.Includes(entity, filter);

    public bool CanWrite(T entity, TFilter filter) => inner.CanWrite(entity, filter);

    public bool CanDelete(T entity, TFilter filter) => inner.CanDelete(entity, filter);

    public OneOf<Expression<Func<T, bool>>, None> Condition(TFilter filter) => inner.Condition(filter);
}
