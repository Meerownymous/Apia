using Apia.Blobs;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// A unit of work on Postgres that commits atomically and is spent once committed; take a new branch for the
/// next piece of work.
/// </summary>
public sealed class PostgresBranch : IBranch
{
    private readonly Lazy<IDocumentSession> session;
    private readonly Lazy<IBranch> inner;

    /// <summary>A branch over the document store, committing through the shared turn of the given guard.</summary>
    public PostgresBranch(
        IDocumentStore store,
        IIdentities identities,
        IWarps warps,
        IBlobs blobs,
        IContents contents,
        IGuard commits,
        IStoresPerCommit<IDocumentSession> stores
    )
        : this(
            new Lazy<IDocumentSession>(() => store.LightweightSession()),
            store,
            identities,
            warps,
            blobs,
            contents,
            commits,
            stores
        )
    {
    }

    private PostgresBranch(
        Lazy<IDocumentSession> session,
        IDocumentStore store,
        IIdentities identities,
        IWarps warps,
        IBlobs blobs,
        IContents contents,
        IGuard commits,
        IStoresPerCommit<IDocumentSession> stores
    )
    {
        this.session = session;
        inner = new Lazy<IBranch>(() =>
            new StoreBranch(
                new PostgresStores(session.Value, identities, stores),
                identities,
                warps,
                blobs,
                contents,
                new RetryingCommitStep(
                    store,
                    identities,
                    stores,
                    new TurnTakingCommitStep(
                        commits,
                        new PostgresCommitStep(store, identities, stores)
                    )
                )
            )
        );
    }

    public IRecall Recall() => inner.Value.Recall();

    public Task Save<T>(T entity) => inner.Value.Save(entity);

    public Task Delete<T>(Guid id) => inner.Value.Delete<T>(id);

    public async Task<OneOf<Committed, Stale>> Commit()
    {
        try
        {
            return await inner.Value.Commit();
        }
        finally
        {
            await session.Value.DisposeAsync();
        }
    }
}
