using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>A scope that answers as the given functions do.</summary>
public abstract class ScopeEnvelope<T>(
    Func<T, bool> includes,
    Func<T, bool> canWrite,
    Func<T, bool> canDelete,
    Func<OneOf<Expression<Func<T, bool>>, None>> condition
)
    : IScope<T>
{
    /// <summary>The scope that answers as the one given.</summary>
    public ScopeEnvelope(IScope<T> inner) : this(inner.Includes, inner.CanWrite, inner.CanDelete, inner.Condition) { }

    /// <summary>A scope whose entities may be read, saved and removed alike.</summary>
    public ScopeEnvelope(Func<T, bool> holds, Func<OneOf<Expression<Func<T, bool>>, None>> condition)
        : this(holds, holds, holds, condition)
    {
    }

    public bool Includes(T entity) => includes(entity);

    public bool CanWrite(T entity) => canWrite(entity);

    public bool CanDelete(T entity) => canDelete(entity);

    public OneOf<Expression<Func<T, bool>>, None> Condition() => condition();
}
