using Apia.Identity;
using Apia.Memory.Store;
using Marten;

namespace Apia.Postgres;

/// <summary>
/// The stores of one Marten session, the change set of them all: the change staging store of each entity that has one,
/// Marten's document table for every other.
/// </summary>
public sealed class PostgresStores(
    IDocumentSession session, IIdentities identities, IChangeStagingStores<IDocumentSession> changeStagingStores
)
    : IStores
{
    public IStore<T> Store<T>() =>
        changeStagingStores.Store<T>(session)
            .Match(
                store => store,
                _ =>
                    new PostgresStore<T>(
                        session,
                        new IdVerifyingIdentity<T>(identities)
                    )
            );
}
