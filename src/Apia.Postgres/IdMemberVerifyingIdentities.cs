using System.Linq.Expressions;
using System.Reflection;
using Apia.Identity;
using Marten;
using Marten.Exceptions;
using OneOf;

namespace Apia.Postgres;

/// <summary>The given identities, compared with the id members of the document store.</summary>
// If an identity names another member than the store uses, it throws InvalidOperationException.
public sealed class IdMemberVerifyingIdentities(IDocumentStore store, IIdentities inner) : IIdentities
{
    /// <summary>The text for an entity that has no id member in the document store.</summary>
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

    /// <summary>The name of the id member that the document store uses for the entity, or "no member".</summary>
    private string StoredIdMember<T>()
    {
        string name;
        try
        {
            // Marten gives null if its mapping names no id member.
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
            // Marten throws if it finds no id member by its conventions.
            name = NO_MEMBER;
        }
        return name;
    }
}
