using System.Linq.Expressions;
using Apia;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Entities whose owner is the one given, who alone sees, changes and removes them.</summary>
public sealed class OwnerScope<T>(Expression<Func<T, Guid>> entityAsOwnerId, Guid ownerId) : IScope<T>
{
    // Interpreted: compiling costs more than testing the few entities a scope lives for.
    private readonly Lazy<Func<T, Guid>> ownerOf = new(() => entityAsOwnerId.Compile(preferInterpretation: true));

    public bool Includes(T entity) => ownerOf.Value(entity) == ownerId;

    public bool CanWrite(T entity) => ownerOf.Value(entity) == ownerId;

    public bool CanDelete(T entity) => ownerOf.Value(entity) == ownerId;

    public OneOf<Expression<Func<T, bool>>, None> Condition() =>
        Expression.Lambda<Func<T, bool>>(
            Expression.Equal(
                entityAsOwnerId.Body,
                Expression.Constant(ownerId)
            ),
            entityAsOwnerId.Parameters
        );
}
