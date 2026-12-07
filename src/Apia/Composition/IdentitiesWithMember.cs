using System.Linq.Expressions;
using Apia.Identity;
using OneOf;

namespace Apia.Composition;

/// <summary>The given identities combined with one more entity type, whose id is held by the given member.</summary>
public sealed class IdentitiesWithMember<TEntity>(IIdentities inner, Expression<Func<TEntity, Guid>> member)
    : IIdentities
{
    private readonly IIdentities identities = new IdentitiesWith<TEntity>(inner, new MemberIdentity<TEntity>(member));

    public OneOf<IIdentity<T>, None> Identity<T>() => identities.Identity<T>();

    public void NoteIdMembers(IIdMembers members)
    {
        identities.NoteIdMembers(members);
        members.Note(member);
    }
}
