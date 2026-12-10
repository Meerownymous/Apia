using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Store;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// The stores of a Postgres memory as its reads use them: each read runs in a session of its own, so several tasks
/// may read at once.
/// </summary>
public sealed class SessionOpeningStores(
    IDocumentStore store, IIdentities identities, IStoresPerCommit<IDocumentSession> specialised
)
    : IStores
{
    public IStore<T> Store<T>() => new SessionOpeningStore<T>(store, identities, specialised);

    /// <summary>The entities of type T, each read in a session of its own, which a specialised store is made in as well.</summary>
    private sealed class SessionOpeningStore<T>(
        IDocumentStore store, IIdentities identities, IStoresPerCommit<IDocumentSession> specialised
    )
        : IStore<T>
    {
        public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
        {
            await using var session = store.LightweightSession();
            return await Opened(session)
                .Entity(id);
        }

        public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
        {
            await using var session = store.LightweightSession();
            return await Opened(session)
                .Versions(ids);
        }

        public async IAsyncEnumerable<T> All()
        {
            await using var session = store.LightweightSession();
            await foreach (var entity in
                Opened(session)
                    .All()
            )
                yield return entity;
        }

        public async IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
        {
            await using var session = store.LightweightSession();
            await foreach (var entity in
                Opened(session)
                    .Matching(conditions)
            )
                yield return entity;
        }

        // A writing belongs into the one transaction of its commit, which PostgresCommitStep opens.
        public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads read) =>
            throw new InvalidOperationException(
                $"The entities of {typeof(T).Name} were written past a commit. A commit to Postgres writes them in "
                + "its own transaction: save through a branch and commit it."
            );

        /// <summary>The store of type T in the given session.</summary>
        private IStore<T> Opened(IDocumentSession session) =>
            new PostgresStores(session, identities, specialised)
                .Store<T>();
    }
}
