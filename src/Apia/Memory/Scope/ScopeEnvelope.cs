using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>A scope made of the given functions.</summary>
public abstract class ScopeEnvelope<T>(
    Func<T, bool> canRead,
    Func<T, bool> canWrite,
    Func<T, bool> canDelete,
    Func<OneOf<ICondition<T>, AllIncluded, NoneIncluded, None>> condition
)
    : IScope<T>
{
    /// <summary>The scope that behaves as the given one.</summary>
    public ScopeEnvelope(IScope<T> inner) : this(inner.CanRead, inner.CanWrite, inner.CanDelete, inner.Condition) { }

    /// <summary>A scope made of the given functions, with the condition as an expression.</summary>
    // A lambda that gives None fits two constructors. The priority picks this one, for authors of scopes write
    // expressions.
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

    /// <summary>A scope with one rule for reading, saving and removing.</summary>
    public ScopeEnvelope(Func<T, bool> holds, Func<OneOf<ICondition<T>, AllIncluded, NoneIncluded, None>> condition)
        : this(holds, holds, holds, condition)
    {
    }

    /// <summary>A scope with one rule for reading, saving and removing, and the condition as an expression.</summary>
    [OverloadResolutionPriority(1)]
    public ScopeEnvelope(Func<T, bool> holds, Func<OneOf<Expression<Func<T, bool>>, None>> statement)
        : this(holds, holds, holds, statement)
    {
    }

    /// <summary>A scope that allows reading, saving and removing where the statement holds.</summary>
    public ScopeEnvelope(Expression<Func<T, bool>> statement)
        : this(
            statement,
            // Interpreted, for compiling costs more than testing the few entities that a scope meets.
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
            // C# does not convert an interface to a union by itself, so FromT0 does it.
            stated =>
                OneOf<ICondition<T>, AllIncluded, NoneIncluded, None>.FromT0(
                    new AsCondition<T>(stated)
                ),
            none => none
        );
}
