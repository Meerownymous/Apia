using Apia.Identity;
using Apia.Memory.Store;
using Marten;

namespace Apia.Postgres;

/// <summary>Stores that use one Marten session.</summary>
// If an entity has no added store, it is in one of Marten's tables.
public sealed class PostgresStores(
    IDocumentSession session,
    IIdentities identities,
    IChangeStagingStores<IDocumentSession> changeStagingStores,
    IColumnValues columnValues
)
    : IStores
{
    /// <summary>Stores with their own column values.</summary>
    public PostgresStores(
        IDocumentSession session, IIdentities identities, IChangeStagingStores<IDocumentSession> changeStagingStores
    )
        : this(session, identities, changeStagingStores, new CompiledColumnValues())
    {
    }

    public IStore<T> Store<T>() =>
        changeStagingStores.Store<T>(session)
            .Match(
                store => store,
                _ =>
                    new PostgresStore<T>(
                        session,
                        new IdVerifyingIdentity<T>(identities),
                        columnValues
                    )
            );
}
