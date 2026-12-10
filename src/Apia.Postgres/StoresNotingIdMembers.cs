using System.Linq.Expressions;
using System.Reflection;
using Apia.Identity;
using Apia.Memory.Store;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// The given specialised stores, noting for every type asked for the member its identity names, ahead of the
/// type's first use.
/// </summary>
public sealed class StoresNotingIdMembers(
    IIdentities identities, IDictionary<Type, MemberInfo> members, IStoresPerCommit<IDocumentSession> inner
)
    : IStoresPerCommit<IDocumentSession>
{
    public OneOf<IStore<T>, None> Store<T>(IDocumentSession session)
    {
        identities.Identity<T>()
            .Switch(Note, _ => { });
        return inner.Store<T>(session);
    }

    /// <summary>
    /// Notes the member of type T where its id names one; a computed id leaves the type to Marten's own convention.
    /// </summary>
    private void Note<T>(Expression<Func<T, Guid>> id)
    {
        // Looking first spares every later read the lock a write takes; writing twice writes the same member.
        if (id.Body is MemberExpression { Expression: ParameterExpression } named && !members.ContainsKey(typeof(T)))
            members[typeof(T)] = named.Member;
    }
}
