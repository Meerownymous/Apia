using Apia.Identity;
using Apia.Memory.Store;
using Marten;

namespace Apia.Postgres;

/// <summary>
/// The stores of one Postgres session, all writing through its transaction: a specialised store where the
/// memory was composed with one, Marten's document table for every other type.
/// </summary>
public sealed class PostgresStores(
    IDocumentSession session, IIdentities identities, IStoresPerCommit<IDocumentSession> specialised
)
    : IStores
{
    public IStore<T> Store<T>() =>
        specialised.Store<T>(session)
            .Match(
                store => store,
                _ =>
                    new PostgresStore<T>(
                        session,
                        new GivenIdentity<T>(identities)
                    )
            );
}
