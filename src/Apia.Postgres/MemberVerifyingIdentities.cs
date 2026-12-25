using System.Linq.Expressions;
using Apia.Identity;
using OneOf;

namespace Apia.Postgres;

/// <summary>Identities that must each name a member of their entity.</summary>
// Throws InvalidOperationException for an identity that computes its id.
public sealed class MemberVerifyingIdentities(IIdentities inner) : IIdentities
{
    public OneOf<EntityId<T>, None> Identity<T>() =>
        inner.Identity<T>()
            .Match(
                // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
                stated => stated.Expression.Body is MemberExpression { Expression: ParameterExpression }
#pragma warning restore STRICT1022
                    ? OneOf<EntityId<T>, None>.FromT0(stated)
                    : throw new InvalidOperationException(
                        $"The identity of {typeof(T).Name} computes the id, so it names no member Marten could keep "
                        + $"it in. Give it as new EntityBlueprint<{typeof(T).Name}>(entity => entity.Member), as an identity "
                        + $"wearing IdentityEnvelope<{typeof(T).Name}>(entity => entity.Member), or compose PostgresMemory "
                        + "with a Marten document store of your own."
                    ),
                none => none
            );
}
