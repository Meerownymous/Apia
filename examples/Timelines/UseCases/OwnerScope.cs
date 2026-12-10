using System.Linq.Expressions;
using Apia;
using Apia.Scope;
using OneOf;

namespace Timelines.UseCases;

/// <summary>Entities of type T whose owner is the one given, who alone sees, changes and removes them.</summary>
public sealed class OwnerScope<T>(Expression<Func<T, Guid>> owner, Guid ownerId) : IScope<T>
{
    // Interpreted, since a scope lives for one wish and tests the few entities that wish reads by id or writes:
    // compiling costs more than all of these tests.
    private readonly Lazy<Func<T, Guid>> ownerOf = new(() => owner.Compile(preferInterpretation: true));

    public bool Includes(T entity) => ownerOf.Value(entity) == ownerId;

    public bool CanWrite(T entity) => ownerOf.Value(entity) == ownerId;

    public bool CanDelete(T entity) => ownerOf.Value(entity) == ownerId;

    public OneOf<Expression<Func<T, bool>>, None> Condition() =>
        Expression.Lambda<Func<T, bool>>(
            Expression.Equal(
                owner.Body,
                Expression.Constant(ownerId)
            ),
            owner.Parameters
        );
}
