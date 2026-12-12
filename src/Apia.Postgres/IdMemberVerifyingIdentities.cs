using System.Linq.Expressions;
using System.Reflection;
using Apia.Identity;
using Marten;
using Marten.Exceptions;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// The given identities, where the document store keeps each entity under the member its identity names; for any
/// other entity it throws InvalidOperationException naming the entity, that member and the mapping the store needs.
/// </summary>
public sealed class IdMemberVerifyingIdentities(IDocumentStore store, IIdentities inner) : IIdentities
{
    public OneOf<EntityId<T>, None> Identity<T>() =>
        inner.Identity<T>()
            .Match(
                stated => stated.Expression.Body is MemberExpression { Expression: ParameterExpression } named
                    && StoredIdMember<T>() != named.Member.Name
                    ? throw new InvalidOperationException(
                        $"The document store keeps {typeof(T).Name} under {StoredIdMember<T>()}, and its identity names "
                        + $"{named.Member.Name}. Map it as options.Schema.For<{typeof(T).Name}>().Identity(entity => "
                        + $"entity.{named.Member.Name})."
                    )
                    : OneOf<EntityId<T>, None>.FromT0(stated),
                none => none
            );

    /// <summary>The name of the member the document store keeps the entity under, or "no member" where it names none.</summary>
    private string StoredIdMember<T>()
    {
        var name = "no member";
        try
        {
            // Marten's document mapping answers its id member as null where it names none.
#pragma warning disable APIA1016
            name = store.Options.FindOrResolveDocumentType(typeof(T)).IdMember?.Name ?? name;
#pragma warning restore APIA1016
        }
        catch (InvalidDocumentException)
        {
            // Marten refuses to map an entity whose id member it finds by no convention.
        }
        return name;
    }
}
