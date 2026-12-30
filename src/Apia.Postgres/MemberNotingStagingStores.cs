using System.Reflection;
using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>Change staging stores that note the id member of each kind of entity they are asked for.</summary>
public sealed class MemberNotingStagingStores(
    IIdentities identities, IDictionary<Type, MemberInfo> members, IChangeStagingStores<IDocumentSession> inner
)
    : IChangeStagingStores<IDocumentSession>
{
    public OneOf<IStore<T>, None> Store<T>(IDocumentSession session)
    {
        identities.Identity<T>()
            .Switch(NoteIdMember, _ => { });
        return inner.Store<T>(session);
    }

    private void NoteIdMember<T>(EntityId<T> id)
    {
        if (!members.ContainsKey(typeof(T)))
            foreach (var member in new EntityMembers(id.Expression.Body))
                members[typeof(T)] = member;
    }
}
