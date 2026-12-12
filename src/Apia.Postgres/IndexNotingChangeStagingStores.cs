using System.Reflection;
using Apia.Indexes;
using Apia.Memory.Store;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>The given change staging stores, noting the members of each index of each entity.</summary>
public sealed class IndexNotingChangeStagingStores(
    IIndexes indexes,
    IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> members,
    IChangeStagingStores<IDocumentSession> inner
)
    : IChangeStagingStores<IDocumentSession>
{
    public OneOf<IStore<T>, None> Store<T>(IDocumentSession session)
    {
        // Looking first spares every later read the lock a write takes; writing twice writes the same members.
        if (!members.ContainsKey(typeof(T)))
            members[typeof(T)] = indexes.Of<T>()
                .Select(index => index.Members)
                .ToList();
        return inner.Store<T>(session);
    }
}
