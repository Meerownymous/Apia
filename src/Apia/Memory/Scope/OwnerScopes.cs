using System.Linq.Expressions;

namespace Apia.Memory.Scope;

/// <summary>Scopes of one entity whose owner is the one given, who alone sees, changes and removes them.</summary>
public sealed class OwnerScopes<T> : ScopesEnvelope
{
    /// <summary>The entities of the given owner, whose id the member holds.</summary>
    public OwnerScopes(Expression<Func<T, Guid>> entityAsOwnerId, Guid ownerId)
        : this(
            entityAsOwnerId,
            // Interpreted: compiling costs more than testing the few entities a scope lives for.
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
