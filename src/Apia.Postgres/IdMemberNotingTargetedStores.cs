using System.Linq.Expressions;
using System.Reflection;
using Apia.Identity;
using Apia.Memory.Store;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>The given stores, noting the member that the identity of each type names.</summary>
public sealed class IdMemberNotingTargetedStores(
    IIdentities identities, IDictionary<Type, MemberInfo> members, ITargetedStores<IDocumentSession> inner
)
    : ITargetedStores<IDocumentSession>
{
    public OneOf<IStore<T>, None> Store<T>(IDocumentSession session)
    {
        identities.Identity<T>()
            .Switch(Note, _ => { });
        return inner.Store<T>(session);
    }

    /// <summary>Notes the member of type T that its id names, where it names one.</summary>
    private void Note<T>(Expression<Func<T, Guid>> id)
    {
        // Looking first spares every later read the lock a write takes; writing twice writes the same member.
        if (id.Body is MemberExpression { Expression: ParameterExpression } named && !members.ContainsKey(typeof(T)))
            members[typeof(T)] = named.Member;
    }
}
