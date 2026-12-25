using System.Reflection;
using Apia.Indexes;
using Apia.Memory.Store;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>The given change staging stores, which note the indexed members of each kind of entity asked for.</summary>
public sealed class IndexNotingStagingStores(
    IIndexes indexes,
    IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> members,
    IChangeStagingStores<IDocumentSession> inner
)
    : IChangeStagingStores<IDocumentSession>
{
    public OneOf<IStore<T>, None> Store<T>(IDocumentSession session)
    {
        // Reading first avoids the lock that each write takes. Writing twice does no harm, for the members are the
        // same.
        if (!members.ContainsKey(typeof(T)))
            members[typeof(T)] = indexes.Of<T>()
                .Select(index => index.Members)
                .ToList();
        return inner.Store<T>(session);
    }
}
