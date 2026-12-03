using Apia;
using Apia.Memory.Store;
using Marten;

namespace Apia.Postgres;

/// <summary>The stores a Postgres branch writes through, all sharing the branch's session.</summary>
public sealed class PostgresStores(IDocumentSession session) : IStores
{
    public IStore<T> Store<T>() => new PostgresStore<T>(session);
}
