using System.Linq.Expressions;
using Apia;
using Apia.Scope;
using OneOf;

namespace Timelines.UseCases;

/// <summary>Entities of type T that the given owner id hands to one person, who alone sees, changes and removes them.</summary>
public sealed class OwnerScope<T>(Expression<Func<T, Guid>> owner) : IScope<T, Guid>
{
    private readonly Lazy<Func<T, Guid>> ownerOf = new(() => owner.Compile());

    public bool Includes(T entity, Guid ownerId) => ownerOf.Value(entity) == ownerId;

    public bool CanWrite(T entity, Guid ownerId) => ownerOf.Value(entity) == ownerId;

    public bool CanDelete(T entity, Guid ownerId) => ownerOf.Value(entity) == ownerId;

    public OneOf<Expression<Func<T, bool>>, None> Condition(Guid ownerId) =>
        Expression.Lambda<Func<T, bool>>(
            Expression.Equal(
                owner.Body,
                Expression.Constant(ownerId)
            ),
            owner.Parameters
        );
}
