using System.Linq.Expressions;
using System.Reflection;
using Apia.Identity;
using Marten;
using Marten.Exceptions;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// The given identities; an entity the document store keeps under another member than its identity names throws
/// InvalidOperationException.
/// </summary>
public sealed class IdMemberVerifyingIdentities(IDocumentStore store, IIdentities inner) : IIdentities
{
    /// <summary>The name that stands for the member of an entity the document store keeps under none.</summary>
    private const string NO_MEMBER = "no member";

    public OneOf<EntityId<T>, None> Identity<T>() =>
        inner.Identity<T>()
            .Match(
                // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
                stated => stated.Expression.Body is MemberExpression { Expression: ParameterExpression } named
#pragma warning restore STRICT1022
                    && StoredIdMember<T>() != named.Member.Name
                    ? throw new InvalidOperationException(
                        $"The document store keeps {typeof(T).Name} under {StoredIdMember<T>()}, and its identity names "
                        + $"{named.Member.Name}. Map it as options.Schema.For<{typeof(T).Name}>().Identity(entity => "
                        + $"entity.{named.Member.Name})."
                    )
                    : OneOf<EntityId<T>, None>.FromT0(stated),
                none => none
            );

    /// <summary>The name of the member the document store keeps the entity under, or "no member".</summary>
    private string StoredIdMember<T>()
    {
        string name;
        try
        {
            // Marten's document mapping answers its id member as null where it names none.
#pragma warning disable STRICT1016
            name = store.Options.FindOrResolveDocumentType(typeof(T)).IdMember switch
            {
                null => NO_MEMBER,
                var member => member.Name
            };
#pragma warning restore STRICT1016
        }
        catch (InvalidDocumentException)
        {
            // Marten refuses to map an entity whose id member it finds by no convention.
            name = NO_MEMBER;
        }
        return name;
    }
}
