using System.Reflection;
using Apia.Indexes;
using Apia.Memory.Store;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>Change staging stores that note the indexed members of each kind of entity they are asked for.</summary>
public sealed class IndexNotingStagingStores(
    IIndexes indexes,
    IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> members,
    IChangeStagingStores<IDocumentSession> inner
)
    : IChangeStagingStores<IDocumentSession>
{
    public OneOf<IStore<T>, None> Store<T>(IDocumentSession session)
    {
        if (!members.ContainsKey(typeof(T)))
            members[typeof(T)] = indexes.Of<T>()
                .Select(index => index.Members)
                .ToList();
        return inner.Store<T>(session);
    }
}
