using System.Linq.Expressions;

namespace Apia.Memory.Scope;

/// <summary>Scopes in which only its owner sees, changes and removes an entity.</summary>
public sealed class OwnerScopes<T> : ScopesEnvelope
{
    public OwnerScopes(Expression<Func<T, Guid>> entityAsOwnerId, Guid ownerId)
        : this(
            entityAsOwnerId,
            // Interpreted, for compiling costs more than testing the few entities that a scope meets.
            new Lazy<Func<T, Guid>>(() => entityAsOwnerId.Compile(preferInterpretation: true)),
            ownerId
        )
    {
    }

    private OwnerScopes(Expression<Func<T, Guid>> entityAsOwnerId, Lazy<Func<T, Guid>> ownerOf, Guid ownerId)
        : base(
            new EntityScopes<T>(
                entity => ownerOf.Value(entity) == ownerId,
                () =>
                    Expression.Lambda<Func<T, bool>>(
                        Expression.Equal(
                            entityAsOwnerId.Body,
                            Expression.Constant(ownerId)
                        ),
                        entityAsOwnerId.Parameters
                    )
            )
        )
    {
    }
}
