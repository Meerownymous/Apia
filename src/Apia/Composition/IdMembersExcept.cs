using System.Linq.Expressions;
using Apia.Identity;

namespace Apia.Composition;

/// <summary>The given id members, deaf to every type the later identities have taken over.</summary>
public sealed class IdMembersExcept(IIdentities later, IIdMembers inner) : IIdMembers
{
    public void Note<T>(Expression<Func<T, Guid>> member) =>
        later.Identity<T>()
            .Switch(_ => { }, _ => inner.Note(member));
}
