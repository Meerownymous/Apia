using System.Linq.Expressions;
using Apia.Identity;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// The given identities, as far as they name a member; one that computes its id throws InvalidOperationException
/// naming the entity.
/// </summary>
public sealed class MemberVerifyingIdentities(IIdentities inner) : IIdentities
{
    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>() =>
        inner.Identity<T>()
            .Match(
                stated => stated.Body is MemberExpression { Expression: ParameterExpression }
                    ? OneOf<Expression<Func<T, Guid>>, None>.FromT0(stated)
                    : throw new InvalidOperationException(
                        $"The identity of {typeof(T).Name} computes the id, so it names no member Marten could keep "
                        + $"it in. Give it as new EntityBlueprint<{typeof(T).Name}>(entity => entity.Member), or compose "
                        + "PostgresMemory with a Marten document store of your own."
                    ),
                none => none
            );
}
