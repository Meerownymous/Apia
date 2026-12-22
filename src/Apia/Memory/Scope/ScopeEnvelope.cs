using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>A scope that answers as the given functions do.</summary>
public abstract class ScopeEnvelope<T>(
    Func<T, bool> canRead,
    Func<T, bool> canWrite,
    Func<T, bool> canDelete,
    Func<OneOf<ICondition<T>, AllIncluded, NoneIncluded, None>> condition
)
    : IScope<T>
{
    /// <summary>The scope that answers as the one given.</summary>
    public ScopeEnvelope(IScope<T> inner) : this(inner.CanRead, inner.CanWrite, inner.CanDelete, inner.Condition) { }

    /// <summary>A scope that answers as the given functions do, its condition a statement.</summary>
    // A lambda that answers None fits both unions, and the statement is the one that authors of scopes write.
    [OverloadResolutionPriority(1)]
    public ScopeEnvelope(
        Func<T, bool> canRead,
        Func<T, bool> canWrite,
        Func<T, bool> canDelete,
        Func<OneOf<Expression<Func<T, bool>>, None>> statement
    )
        : this(canRead, canWrite, canDelete, () => StatedCondition(statement()))
    {
    }

    /// <summary>A scope whose entities may be read, saved and removed alike.</summary>
    public ScopeEnvelope(Func<T, bool> holds, Func<OneOf<ICondition<T>, AllIncluded, NoneIncluded, None>> condition)
        : this(holds, holds, holds, condition)
    {
    }

    /// <summary>A scope whose entities may be read, saved and removed alike, its condition a statement.</summary>
    [OverloadResolutionPriority(1)]
    public ScopeEnvelope(Func<T, bool> holds, Func<OneOf<Expression<Func<T, bool>>, None>> statement)
        : this(holds, holds, holds, statement)
    {
    }

    /// <summary>A scope whose entities may be read, saved and removed where they meet the statement.</summary>
    public ScopeEnvelope(Expression<Func<T, bool>> statement)
        : this(
            statement,
            // Interpreted: compiling costs more than testing the few entities a scope lives for.
            new Lazy<Func<T, bool>>(() => statement.Compile(preferInterpretation: true))
        )
    {
    }

    private ScopeEnvelope(Expression<Func<T, bool>> statement, Lazy<Func<T, bool>> holds)
        : this(
            entity => holds.Value(entity),
            () => statement
        )
    {
    }

    public bool CanRead(T entity) => canRead(entity);

    public bool CanWrite(T entity) => canWrite(entity);

    public bool CanDelete(T entity) => canDelete(entity);

    public OneOf<ICondition<T>, AllIncluded, NoneIncluded, None> Condition() => condition();

    /// <summary>The statement as the condition of a scope.</summary>
    private static OneOf<ICondition<T>, AllIncluded, NoneIncluded, None> StatedCondition(
        OneOf<Expression<Func<T, bool>>, None> statement
    ) =>
        statement.Match(
            // A condition is an interface, which becomes a union only through FromT0.
            stated =>
                OneOf<ICondition<T>, AllIncluded, NoneIncluded, None>.FromT0(
                    new AsCondition<T>(stated)
                ),
            none => none
        );
}
