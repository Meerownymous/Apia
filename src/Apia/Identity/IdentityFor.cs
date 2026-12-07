using System.Linq.Expressions;
using OneOf;

namespace Apia.Identity;

/// <summary>
/// The identity of entities of type T, whose id the given member holds: <c>new IdentityFor&lt;Post&gt;(post =>
/// post.PostId)</c>.
/// </summary>
public sealed class IdentityFor<TEntity>(Expression<Func<TEntity, Guid>> member) : IIdentities
{
    private readonly IIdentity<TEntity> identity = new MemberIdentity<TEntity>(member);

    public OneOf<IIdentity<T>, None> Identity<T>() =>
        identity is IIdentity<T> given ? OneOf<IIdentity<T>, None>.FromT0(given) : new None(typeof(T));

    public void NoteIdMembers(IIdMembers members) => members.Note(member);
}
