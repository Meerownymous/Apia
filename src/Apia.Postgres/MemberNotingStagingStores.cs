using System.Reflection;
using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>Change staging stores that note the id member of each kind of entity asked for.</summary>
public sealed class MemberNotingStagingStores(
    IIdentities identities, IDictionary<Type, MemberInfo> members, IChangeStagingStores<IDocumentSession> inner
)
    : IChangeStagingStores<IDocumentSession>
{
    public OneOf<IStore<T>, None> Store<T>(IDocumentSession session)
    {
        identities.Identity<T>()
            .Switch(Note, _ => { });
        return inner.Store<T>(session);
    }

    /// <summary>Notes the member the identity names, if any.</summary>
    private void Note<T>(EntityId<T> id)
    {
        // Reading first avoids the lock that each write takes. Writing twice does no harm, for the member is the same.
        if (!members.ContainsKey(typeof(T)))
            foreach (var member in new EntityMembers(id.Expression.Body))
                members[typeof(T)] = member;
    }
}
