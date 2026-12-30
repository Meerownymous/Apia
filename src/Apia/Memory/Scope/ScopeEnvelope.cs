using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scope made of functions.</summary>
public abstract class ScopeEnvelope<T>(
    Func<T, bool> canRead,
    Func<T, bool> canWrite,
    Func<T, bool> canDelete,
    Func<OneOf<ICondition<T>, AllIncluded, NoneIncluded, None>> condition
)
    : IScope<T>
{
    /// <summary>Scope that behaves like the given one.</summary>
    public ScopeEnvelope(IScope<T> inner) : this(inner.CanRead, inner.CanWrite, inner.CanDelete, inner.Condition) { }

    /// <summary>Scope made of functions, with the condition as an expression.</summary>
    // A lambda that returns None fits two constructors, and the priority picks this one.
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

    /// <summary>One rule for reading, saving and removing.</summary>
    public ScopeEnvelope(Func<T, bool> holds, Func<OneOf<ICondition<T>, AllIncluded, NoneIncluded, None>> condition)
        : this(holds, holds, holds, condition)
    {
    }

    /// <summary>One rule for reading, saving and removing, with the condition as an expression.</summary>
    [OverloadResolutionPriority(1)]
    public ScopeEnvelope(Func<T, bool> holds, Func<OneOf<Expression<Func<T, bool>>, None>> statement)
        : this(holds, holds, holds, statement)
    {
    }

    /// <summary>Reading, saving and removing are allowed if the statement is true.</summary>
    public ScopeEnvelope(Expression<Func<T, bool>> statement)
        : this(
            statement,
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

    private static OneOf<ICondition<T>, AllIncluded, NoneIncluded, None> StatedCondition(
        OneOf<Expression<Func<T, bool>>, None> statement
    ) =>
        statement.Match(
            stated =>
                OneOf<ICondition<T>, AllIncluded, NoneIncluded, None>.FromT0(new AsCondition<T>(stated)),
            none => none
        );
}
