using System.Reflection;
using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Null;
using Marten;
using Marten.Exceptions;
using OneOf;

namespace Apia.Postgres;

/// <summary>Identities, compared with the id members of the document store.</summary>
// Throws InvalidOperationException if the store uses another member than the identity names.
public sealed class IdMemberVerifyingIdentities(IDocumentStore store, IIdentities inner) : IIdentities
{
    private const string NO_MEMBER = "no member";

    public OneOf<EntityId<T>, None> Identity<T>() =>
        inner.Identity<T>()
            .Match(
                stated =>
                    OneOf<EntityId<T>, None>.FromT0(
                        Verified(stated)
                    ),
                none => none
            );

    /// <summary>The given id, if the document store keeps the entity under its member.</summary>
    private EntityId<T> Verified<T>(EntityId<T> stated)
    {
        foreach (var named in new EntityMembers(stated.Expression.Body))
            if (named.Name != StoredIdMember<T>())
                throw new InvalidOperationException(
                    $"The document store keeps {typeof(T).Name} under {StoredIdMember<T>()}, and its identity names "
                    + $"{named.Name}. Map it as options.Schema.For<{typeof(T).Name}>().Identity(entity => "
                    + $"entity.{named.Name})."
                );
        return stated;
    }

    /// <summary>Name of the entity's id member in the document store, or "no member".</summary>
    private string StoredIdMember<T>()
    {
        string name;
        try
        {
            // Marten gives null if its mapping names no id member.
            name = new NullFallback<MemberInfo, string>(
                store.Options.FindOrResolveDocumentType(typeof(T)).IdMember,
                member => member.Name,
                () => NO_MEMBER
            ).Value();
        }
        catch (InvalidDocumentException)
        {
            // Marten throws if it finds no id member by its conventions.
            name = NO_MEMBER;
        }
        return name;
    }
}
