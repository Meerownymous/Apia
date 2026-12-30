using System.Reflection;
using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Null;
using Marten;
using Marten.Exceptions;
using OneOf;

namespace Apia.Postgres;

/// <summary>Identities that are checked against the id members of the document store.</summary>
// Throws InvalidOperationException if the store uses a different member than the one the identity names.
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

    private string StoredIdMember<T>()
    {
        string name;
        try
        {
            name = new NullFallback<MemberInfo, string>(
                store.Options.FindOrResolveDocumentType(typeof(T)).IdMember,
                member => member.Name,
                () => NO_MEMBER
            ).Value();
        }
        catch (InvalidDocumentException)
        {
            name = NO_MEMBER;
        }
        return name;
    }
}
