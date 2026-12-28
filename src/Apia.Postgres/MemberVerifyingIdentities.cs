using Apia.Identity;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Postgres;

/// <summary>Identities that must each name a member of their entity.</summary>
// Throws InvalidOperationException for an identity that computes its id.
public sealed class MemberVerifyingIdentities(IIdentities inner) : IIdentities
{
    public OneOf<EntityId<T>, None> Identity<T>() =>
        inner.Identity<T>()
            .Match(
                stated => new IsEntityMember(stated.Expression.Body)
                    .Holds()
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
