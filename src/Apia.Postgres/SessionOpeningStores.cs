using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Store;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// Stores that open a session of their own for each read, so several tasks may read at once, and refuse every write
/// with InvalidOperationException.
/// </summary>
public sealed class SessionOpeningStores(
    IDocumentStore store, IIdentities identities, ITargetedStores<IDocumentSession> specialised
)
    : IStores
{
    public IStore<T> Store<T>() => new SessionOpeningStore<T>(store, identities, specialised);

    /// <summary>The entities of type T, each read in a session of its own.</summary>
    private sealed class SessionOpeningStore<T>(
        IDocumentStore store, IIdentities identities, ITargetedStores<IDocumentSession> specialised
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
