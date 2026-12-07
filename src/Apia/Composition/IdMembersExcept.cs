using System.Linq.Expressions;
using Apia.Identity;

namespace Apia.Composition;

/// <summary>The given id members, deaf to the type a later identity has taken over.</summary>
public sealed class IdMembersExcept<TEntity>(IIdMembers inner) : IIdMembers
{
    public void Note<T>(Expression<Func<T, Guid>> member)
    {
        if (typeof(T) != typeof(TEntity))
            inner.Note(member);
    }
}
